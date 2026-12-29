using FluentResults;
using MediatR;
using Product.Domain.Contracts.Command;
using Product.Domain.Contracts.Mediator;
using Product.Domain.Contracts.Notification;
using Product.Domain.Contracts.Query;
using Product.Domain.Contracts.Responses;

namespace Product.CrossCutting.handlers;

public class MediatorHandler(IMediator mediator) : IMediatorHandler
{

    #region Events

    public async Task<TD> SendEventStructResponse<T, TD>(T @event) where T : IGenericResponse where TD : struct
    {
        var result = await mediator.Send(@event);
        return (TD)result!;
    }

    public async Task<TD> SendEventObjectResponse<T, TD>(T @event) where T : IGenericResponse where TD : class
    {
        var result = await mediator.Send(@event);
        return (TD)result!;
    }

    public async Task PublishEvent<T>(T @event) where T : IGenericNotification
    {
        await mediator.Publish(@event);
    }

    #endregion

    #region Commands

    public Task<Result> SendCommand(IGenericCommand command, CancellationToken cancellationToken = default)
    {
        return mediator.Send(command, cancellationToken);
    }

    public Task<Result<T>> SendCommand<T>(IGenericCommand<T> command, CancellationToken cancellationToken = default)
    {
        return mediator.Send(command, cancellationToken);
    }

    #endregion

    #region Queries

    public Task<Result<T>> SendQuery<T>(IGenericQuery<T> query, CancellationToken cancellationToken = default)
    {
        return mediator.Send(query, cancellationToken);
    }

    #endregion
}
