using FluentResults;
using MediatR;
using Microsoft.Extensions.Logging;

namespace Product.CrossCutting.GlobalException;

public class GlobalExceptionPipelineBehavior<TRequest, TResponse>(
    ILogger<GlobalExceptionPipelineBehavior<TRequest, TResponse>> logger) : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : ResultBase, new()
{
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogError(exception, "Erro inesperado ao processar {RequestName}", typeof(TRequest).Name);

            var result = new TResponse();
            result.Reasons.Add(new Error("Ocorreu um erro inesperado."));
            return result;
        }
    }
}
