using FluentResults;
using MediatR;

namespace Product.Domain.Contracts.Command;

public interface IGenericCommand : IRequest<Result>;

public interface IGenericCommand<T> : IRequest<Result<T>>;
