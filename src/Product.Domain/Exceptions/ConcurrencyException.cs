namespace Product.Domain.Exceptions;

public class ConcurrencyException(Exception innerException)
    : Exception("O registro foi alterado por outra operação.", innerException);
