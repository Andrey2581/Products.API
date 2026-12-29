namespace Product.Domain.Exceptions;

public class DuplicateRecordException(Exception innerException)
    : Exception("O registro viola um índice único.", innerException);
