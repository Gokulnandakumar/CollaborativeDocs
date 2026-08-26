using System.Reflection;
using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Application.Features.Documents.Commands.CreateDocument;
using CollaborativeDocs.Application.Features.Documents.Commands.DeleteDocument;
using CollaborativeDocs.Application.Features.Documents.Commands.RenameDocument;
using CollaborativeDocs.Application.Features.Documents.Commands.SaveDocument;
using CollaborativeDocs.Application.Features.Documents.Queries.GetDocumentById;
using CollaborativeDocs.Application.Features.Sharing.Commands.RemoveCollaborator;
using CollaborativeDocs.Application.Features.Sharing.Commands.ShareDocument;
using CollaborativeDocs.Domain.Entities;
using CollaborativeDocs.Domain.Enums;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace CollaborativeDocs.UnitTests.Application;

public class DocumentCommandHandlerTests
{
    private readonly Mock<IDocumentRepository> _documentRepositoryMock = new();
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<ICacheService> _cacheServiceMock = new();

    private void SetRowVersion(Document document, byte[] rowVersion)
    {
        var field = typeof(Document).GetProperty(nameof(Document.RowVersion));
        field?.SetValue(document, rowVersion);
    }

    [Fact]
    public async Task CreateDocument_ShouldPersistDocumentAndInvalidateCache()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var handler = new CreateDocumentCommandHandler(
            _documentRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object);

        var command = new CreateDocumentCommand("Architecture Plan", "# Initial", userId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().Be("Architecture Plan");
        result.Value.OwnerId.Should().Be(userId);

        _documentRepositoryMock.Verify(r => r.AddAsync(It.IsAny<Document>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _cacheServiceMock.Verify(c => c.RemoveByPrefixAsync($"user_docs:{userId}", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RenameDocument_WithMatchingRowVersion_ShouldUpdateTitle()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("Old Title", ownerId);
        var initialRowVersion = new byte[] { 1, 2, 3, 4 };
        SetRowVersion(doc, initialRowVersion);

        _documentRepositoryMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);

        var handler = new RenameDocumentCommandHandler(
            _documentRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object);

        var command = new RenameDocumentCommand(doc.Id, "New Title", Convert.ToBase64String(initialRowVersion), ownerId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Title.Should().Be("New Title");
        doc.Title.Should().Be("New Title");
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RenameDocument_WithStaleRowVersion_ShouldThrowDocumentConcurrencyException()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("Old Title", ownerId);
        var serverRowVersion = new byte[] { 1, 2, 3, 4 };
        var staleRowVersion = new byte[] { 9, 9, 9, 9 };
        SetRowVersion(doc, serverRowVersion);

        _documentRepositoryMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);

        var handler = new RenameDocumentCommandHandler(
            _documentRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object);

        var command = new RenameDocumentCommand(doc.Id, "New Title", Convert.ToBase64String(staleRowVersion), ownerId);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<DocumentConcurrencyException>();
    }

    [Fact]
    public async Task SaveDocument_WithValidPermission_ShouldUpdateContent()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("My Doc", ownerId);
        _documentRepositoryMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);

        var handler = new SaveDocumentCommandHandler(
            _documentRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object);

        var command = new SaveDocumentCommand(doc.Id, "## Updated Markdown", "", ownerId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        doc.Content.MarkdownText.Should().Be("## Updated Markdown");
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ShareDocument_WhenInvitedUserExists_ShouldAddCollaborator()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("Doc", ownerId);
        var targetUser = new User("bob@example.com", "hash", "Bob");

        _documentRepositoryMock.Setup(r => r.GetByIdWithDetailsAsync(doc.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);
        _userRepositoryMock.Setup(r => r.GetByEmailAsync("bob@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(targetUser);

        var handler = new ShareDocumentCommandHandler(
            _documentRepositoryMock.Object,
            _userRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object);

        var command = new ShareDocumentCommand(doc.Id, "bob@example.com", (int)PermissionRole.Editor, ownerId);

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        doc.Collaborators.Should().HaveCount(2);
        doc.HasPermission(targetUser.Id, PermissionRole.Editor).Should().BeTrue();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteDocument_ByNonOwner_ShouldThrowUnauthorizedDocumentAccessException()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var hackerId = Guid.NewGuid();
        var doc = new Document("Doc", ownerId);

        _documentRepositoryMock.Setup(r => r.GetByIdAsync(doc.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(doc);

        var handler = new DeleteDocumentCommandHandler(
            _documentRepositoryMock.Object,
            _unitOfWorkMock.Object,
            _cacheServiceMock.Object);

        var command = new DeleteDocumentCommand(doc.Id, hackerId);

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UnauthorizedDocumentAccessException>();
    }
}
