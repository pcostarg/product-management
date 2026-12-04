using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ProductManagement.Infrastructure.Persistence;

public static class DbUpdateExceptionExtensions
{
    internal const int SqlErrorUniqueIndexViolation = 2601;
    internal const int SqlErrorUniqueConstraintViolation = 2627;
    internal const int SqlErrorConstraintViolation = 547;
    internal const int SqlErrorSequenceExhausted = 11728;

    public static bool IsUniqueConstraintViolation(
        this DbUpdateException exception,
        string? constraintName = null)
    {
        SqlException? sqlException = FindSqlException(exception);
        return sqlException is not null
            && MatchesUniqueConstraint(sqlException.Number, sqlException.Message, constraintName);
    }

    public static bool IsForeignKeyViolation(
        this DbUpdateException exception,
        string constraintName)
    {
        SqlException? sqlException = FindSqlException(exception);
        return sqlException is not null
            && MatchesForeignKey(sqlException.Number, sqlException.Message, constraintName);
    }

    public static bool IsSequenceExhausted(
        this DbUpdateException exception,
        string? sequenceName = null)
    {
        SqlException? sqlException = FindSqlException(exception);
        return sqlException is not null
            && MatchesSequenceExhausted(sqlException.Number, sqlException.Message, sequenceName);
    }

    internal static bool MatchesUniqueConstraint(int errorNumber, string message, string? constraintName) =>
        errorNumber is SqlErrorUniqueIndexViolation or SqlErrorUniqueConstraintViolation
        && MatchesName(message, constraintName);

    internal static bool MatchesForeignKey(int errorNumber, string message, string constraintName) =>
        errorNumber == SqlErrorConstraintViolation
        && !string.IsNullOrWhiteSpace(constraintName)
        && message.Contains(constraintName, StringComparison.OrdinalIgnoreCase);

    internal static bool MatchesSequenceExhausted(int errorNumber, string message, string? sequenceName) =>
        errorNumber == SqlErrorSequenceExhausted
        && MatchesName(message, sequenceName);

    private static bool MatchesName(string message, string? expectedName) =>
        string.IsNullOrWhiteSpace(expectedName)
        || message.Contains(expectedName, StringComparison.OrdinalIgnoreCase);

    private static SqlException? FindSqlException(Exception? exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqlException sqlException)
            {
                return sqlException;
            }
        }

        return null;
    }
}
