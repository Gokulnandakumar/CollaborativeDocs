namespace CollaborativeDocs.Domain.Exceptions;

public class DomainException : Exception
{
    public int StatusCode { get; }

    public DomainException(string message, int statusCode = 400) : base(message)
    {
        StatusCode = statusCode;
    }
}

public class DocumentNotFoundException : DomainException
{
    public Guid DocumentId { get; }

    public DocumentNotFoundException(Guid documentId)
        : base($"Document with ID '{documentId}' was not found.", 404)
    {
        DocumentId = documentId;
    }
}

public class UnauthorizedDocumentAccessException : DomainException
{
    public Guid DocumentId { get; }
    public Guid UserId { get; }

    public UnauthorizedDocumentAccessException(Guid documentId, Guid userId)
        : base($"User '{userId}' is not authorized to perform this operation on Document '{documentId}'.", 403)
    {
        DocumentId = documentId;
        UserId = userId;
    }
}

public class DocumentConcurrencyException : DomainException
{
    public Guid DocumentId { get; }

    public DocumentConcurrencyException(Guid documentId)
        : base($"Document '{documentId}' has been modified by another process. Please refresh and reapply your changes.", 409)
    {
        DocumentId = documentId;
    }
}

public class UserAlreadyExistsException : DomainException
{
    public string Email { get; }

    public UserAlreadyExistsException(string email)
        : base($"A user with email '{email}' already exists.", 409)
    {
        Email = email;
    }
}

public class InvalidCredentialsException : DomainException
{
    public InvalidCredentialsException()
        : base("Invalid email or password.", 401)
    {
    }
}

public class InvalidTokenException : DomainException
{
    public InvalidTokenException(string message)
        : base(message, 401)
    {
    }
}
