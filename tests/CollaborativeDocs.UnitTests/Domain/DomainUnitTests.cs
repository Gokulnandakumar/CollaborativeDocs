using CollaborativeDocs.Domain.Entities;
using CollaborativeDocs.Domain.Enums;
using CollaborativeDocs.Domain.Exceptions;
using FluentAssertions;
using Xunit;

namespace CollaborativeDocs.UnitTests.Domain;

public class UserTests
{
    [Fact]
    public void Constructor_WithValidData_ShouldCreateUser()
    {
        // Arrange & Act
        var user = new User("test@example.com", "hashed_password", "Test User");

        // Assert
        user.Id.Should().NotBeEmpty();
        user.Email.Should().Be("test@example.com");
        user.DisplayName.Should().Be("Test User");
        user.PasswordHash.Should().Be("hashed_password");
        user.RefreshTokens.Should().BeEmpty();
    }

    [Theory]
    [InlineData("", "hash", "Name")]
    [InlineData("test@example.com", "", "Name")]
    [InlineData("test@example.com", "hash", "")]
    public void Constructor_WithInvalidData_ShouldThrowArgumentException(string email, string hash, string name)
    {
        // Act
        var act = () => new User(email, hash, name);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void AddRefreshToken_ShouldAppendActiveToken()
    {
        // Arrange
        var user = new User("test@example.com", "hash", "Test User");
        var token = "sample_refresh_token";
        var expiry = DateTime.UtcNow.AddDays(7);

        // Act
        user.AddRefreshToken(token, expiry);

        // Assert
        user.RefreshTokens.Should().HaveCount(1);
        var added = user.RefreshTokens.First();
        added.Token.Should().Be(token);
        added.IsActive.Should().BeTrue();
        added.IsRevoked.Should().BeFalse();
        added.IsExpired.Should().BeFalse();
    }

    [Fact]
    public void RevokeRefreshToken_ShouldMarkTokenAsRevoked()
    {
        // Arrange
        var user = new User("test@example.com", "hash", "Test User");
        var token = "sample_token";
        user.AddRefreshToken(token, DateTime.UtcNow.AddDays(7));

        // Act
        user.RevokeRefreshToken(token, "replacement_token");

        // Assert
        var revoked = user.RefreshTokens.First();
        revoked.IsRevoked.Should().BeTrue();
        revoked.IsActive.Should().BeFalse();
        revoked.ReplacedByToken.Should().Be("replacement_token");
    }
}

public class DocumentTests
{
    [Fact]
    public void Constructor_ShouldInitializeAggregateWithDefaults()
    {
        // Arrange
        var ownerId = Guid.NewGuid();

        // Act
        var doc = new Document("My Spec", ownerId, "# Initial Markdown");

        // Assert
        doc.Id.Should().NotBeEmpty();
        doc.Title.Should().Be("My Spec");
        doc.OwnerId.Should().Be(ownerId);
        doc.CurrentVersion.Should().Be(1);
        doc.Content.Should().NotBeNull();
        doc.Content.MarkdownText.Should().Be("# Initial Markdown");
        doc.Collaborators.Should().HaveCount(1);
        doc.Collaborators.First().UserId.Should().Be(ownerId);
        doc.Collaborators.First().Permission.Should().Be(PermissionRole.Owner);
        doc.Versions.Should().HaveCount(1);
        doc.Versions.First().VersionNumber.Should().Be(1);
    }

    [Fact]
    public void Rename_ByEditor_ShouldUpdateTitle()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("Old Title", ownerId);

        // Act
        doc.Rename("New Title", ownerId);

        // Assert
        doc.Title.Should().Be("New Title");
    }

    [Fact]
    public void Rename_ByUnauthorizedUser_ShouldThrowUnauthorizedAccessException()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var hackerId = Guid.NewGuid();
        var doc = new Document("Old Title", ownerId);

        // Act
        var act = () => doc.Rename("Hacked Title", hackerId);

        // Assert
        act.Should().Throw<UnauthorizedDocumentAccessException>();
    }

    [Fact]
    public void AddCollaborator_ByOwner_ShouldGrantPermission()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var editorId = Guid.NewGuid();
        var doc = new Document("Doc", ownerId);

        // Act
        doc.AddOrUpdateCollaborator(editorId, PermissionRole.Editor, ownerId);

        // Assert
        doc.Collaborators.Should().HaveCount(2);
        doc.HasPermission(editorId, PermissionRole.Editor).Should().BeTrue();
        doc.HasPermission(editorId, PermissionRole.Owner).Should().BeFalse();
    }

    [Fact]
    public void CreateVersionSnapshot_ShouldIncrementVersionNumber()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("Doc", ownerId, "V1 Content");

        // Act
        doc.UpdateContent("V2 Content", null, ownerId);
        var snapshot = doc.CreateVersionSnapshot(ownerId);

        // Assert
        snapshot.VersionNumber.Should().Be(2);
        snapshot.Content.Should().Be("V2 Content");
        doc.CurrentVersion.Should().Be(2);
        doc.Versions.Should().HaveCount(2);
    }

    [Fact]
    public void RestoreVersion_ShouldRevertContentAndCreateNewSnapshot()
    {
        // Arrange
        var ownerId = Guid.NewGuid();
        var doc = new Document("Doc", ownerId, "V1 Content");
        doc.UpdateContent("V2 Content", null, ownerId);
        doc.CreateVersionSnapshot(ownerId); // Version 2

        // Act
        doc.RestoreVersion(1, ownerId); // Restore Version 1

        // Assert
        doc.Content.MarkdownText.Should().Be("V1 Content");
        doc.CurrentVersion.Should().Be(3);
        doc.Versions.Should().HaveCount(3);
        doc.Versions.Last().Content.Should().Be("V1 Content");
    }
}
