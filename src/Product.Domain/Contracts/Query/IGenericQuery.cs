using FluentResults;
using MediatR;

namespace Product.Domain.Contracts.Query;

public interface IGenericQuery<T> : IRequest<Result<T>>;
