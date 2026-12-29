using FluentResults;

namespace Product.Domain.Errors;

public class NotFoundError(string message) : Error(message);
