using FluentResults;

namespace Product.Domain.Errors;

public class ConflictError(string message) : Error(message);
