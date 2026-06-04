namespace CopilotDemo.Shared.Directory;

/// <summary>
/// Raised when the underlying directory provider (LDAP) cannot be reached or returns
/// an unexpected error. Mapped to a 502 Bad Gateway by the API ExceptionMiddleware.
/// </summary>
public sealed class DirectoryException : Exception
{
    public DirectoryException(string message) : base(message)
    {
    }

    public DirectoryException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
