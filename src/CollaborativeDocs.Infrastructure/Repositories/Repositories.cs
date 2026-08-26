using CollaborativeDocs.Domain.Entities;
using CollaborativeDocs.Domain.Interfaces;
using CollaborativeDocs.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace CollaborativeDocs.Infrastructure.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly ApplicationDbContext _context;

    public UnitOfWork(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return await _context.SaveChangesAsync(cancellationToken);
    }
}

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        return await _context.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);
    }

    public async Task<User?> GetByRefreshTokenAsync(string token, CancellationToken cancellationToken = default)
    {
        return await _context.Users
            .Include(u => u.RefreshTokens)
            .FirstOrDefaultAsync(u => u.RefreshTokens.Any(r => r.Token == token), cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
    }

    public void Update(User user)
    {
        if (_context.Entry(user).State == EntityState.Detached)
        {
            _context.Users.Attach(user);
            _context.Entry(user).State = EntityState.Modified;
        }

        foreach (var token in user.RefreshTokens)
        {
            if (_context.Entry(token).State == EntityState.Detached)
            {
                _context.RefreshTokens.Add(token);
            }
        }
    }
}

public class DocumentRepository : IDocumentRepository
{
    private readonly ApplicationDbContext _context;

    public DocumentRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .Include(d => d.Content)
            .Include(d => d.Collaborators)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<Document?> GetByIdWithDetailsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .Include(d => d.Content)
            .Include(d => d.Collaborators)
                .ThenInclude(c => c.User)
            .Include(d => d.Versions)
            .FirstOrDefaultAsync(d => d.Id == id, cancellationToken);
    }

    public async Task<IReadOnlyList<Document>> GetUserDocumentsAsync(Guid userId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .Where(d => d.OwnerId == userId || d.Collaborators.Any(c => c.UserId == userId))
            .OrderByDescending(d => d.UpdatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Include(d => d.Collaborators)
            .ToListAsync(cancellationToken);
    }

    public async Task<int> GetUserDocumentsCountAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        return await _context.Documents
            .AsNoTracking()
            .CountAsync(d => d.OwnerId == userId || d.Collaborators.Any(c => c.UserId == userId), cancellationToken);
    }

    public async Task AddAsync(Document document, CancellationToken cancellationToken = default)
    {
        await _context.Documents.AddAsync(document, cancellationToken);
    }

    public void Update(Document document)
    {
        if (_context.Entry(document).State == EntityState.Detached)
        {
            _context.Documents.Attach(document);
            _context.Entry(document).State = EntityState.Modified;
        }

        foreach (var version in document.Versions)
        {
            if (_context.Entry(version).State == EntityState.Detached)
            {
                _context.DocumentVersions.Add(version);
            }
        }

        foreach (var collab in document.Collaborators)
        {
            if (_context.Entry(collab).State == EntityState.Detached)
            {
                _context.DocumentCollaborators.Add(collab);
            }
        }
    }

    public void Delete(Document document)
    {
        _context.Documents.Remove(document);
    }
}
