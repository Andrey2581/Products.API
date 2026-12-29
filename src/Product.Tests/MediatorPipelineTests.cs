using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Product.Application.Configurations;
using Product.CrossCutting.Configurations;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Mediator;
using Product.Domain.Errors;

namespace Product.Tests;

public class MediatorPipelineTests
{
    private readonly LogCollector _logs = new();

    [Fact]
    public async Task Valid_command_reaches_the_handler()
    {
        var result = await Send(new TestCommand("ok"));

        Assert.True(result.IsSuccess);
        Assert.Equal("ok", result.Value);
    }

    [Fact]
    public async Task Invalid_command_returns_validation_error_with_property_name()
    {
        var result = await Send(new TestCommand(""));

        var error = Assert.IsType<ValidationError>(Assert.Single(result.Errors));
        Assert.Equal(nameof(TestCommand.Name), error.PropertyName);
    }

    [Theory]
    [InlineData("handler-throws")]
    [InlineData("validator-throws")]
    public async Task Exception_is_logged_and_its_message_is_not_exposed(string name)
    {
        var result = await Send(new TestCommand(name));

        Assert.DoesNotContain("segredo", Assert.Single(result.Errors).Message);
        Assert.Contains("segredo", Assert.Single(_logs.Exceptions).Message);
    }

    [Fact]
    public async Task Cancellation_is_not_turned_into_an_error_result()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Send(new TestCommand("ok"), new CancellationToken(canceled: true)));
    }

    private async Task<Result<string>> Send(TestCommand command, CancellationToken cancellationToken = default)
    {
        await using var provider = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(_logs))
            .ConfigureCrossCutting()
            .ConfigureApplication(new ConfigurationBuilder().Build())
            .AddScoped<IRequestHandler<TestCommand, Result<string>>, TestCommandHandler>()
            .AddScoped<IValidator<TestCommand>, TestCommandValidator>()
            .BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<IMediatorHandler>()
            .SendCommand(command, cancellationToken);
    }

    public record TestCommand(string Name) : IGenericCommand<string>;

    private class TestCommandHandler : IRequestHandler<TestCommand, Result<string>>
    {
        public Task<Result<string>> Handle(TestCommand request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return request.Name == "handler-throws"
                ? throw new InvalidOperationException("segredo")
                : Task.FromResult(Result.Ok(request.Name));
        }
    }

    private class TestCommandValidator : AbstractValidator<TestCommand>
    {
        public TestCommandValidator()
        {
            RuleFor(c => c.Name).NotEmpty()
                .Must(name => name == "validator-throws" ? throw new InvalidOperationException("segredo") : true);
        }
    }

    private class LogCollector : ILoggerProvider, ILogger
    {
        public List<Exception> Exceptions { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Dispose() { }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (exception is not null) Exceptions.Add(exception);
        }
    }
}
