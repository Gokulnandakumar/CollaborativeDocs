using CollaborativeDocs.Application.Common.Interfaces;
using CollaborativeDocs.Application.Features.Auth.Commands.Login;
using CollaborativeDocs.Application.Features.Auth.Commands.RefreshToken;
using CollaborativeDocs.Application.Features.Auth.Commands.RegisterUser;
using CollaborativeDocs.Domain.Entities;
using CollaborativeDocs.Domain.Exceptions;
using CollaborativeDocs.Domain.Interfaces;
using FluentAssertions;
using Moq;
using Xunit;

namespace CollaborativeDocs.UnitTests.Application;

public class AuthCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock = new();
    private readonly Mock<IPasswordHasher> _passwordHasherMock = new();
    private readonly Mock<IJwtTokenGenerator> _jwtTokenGeneratorMock = new();
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();

    public AuthCommandHandlerTests()
    {
        _jwtTokenGeneratorMock.Setup(j => j.AccessTokenExpirationSeconds).Returns(900);
        _jwtTokenGeneratorMock.Setup(j => j.GenerateAccessToken(It.IsAny<User>())).Returns("jwt_access_token");
        _jwtTokenGeneratorMock.Setup(j => j.GenerateRefreshToken()).Returns("refresh_token_abc");
    }

    [Fact]
    public async Task RegisterUser_WhenEmailIsUnique_ShouldCreateUserAndReturnTokens()
    {
        // Arrange
        _userRepositoryMock.Setup(r => r.GetByEmailAsync("alice@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);
        _passwordHasherMock.Setup(p => p.HashPassword("Password123!"))
            .Returns("hashed_pwd");

        var handler = new RegisterUserCommandHandler(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _jwtTokenGeneratorMock.Object,
            _unitOfWorkMock.Object);

        var command = new RegisterUserCommand("alice@test.com", "Password123!", "Alice");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be("jwt_access_token");
        result.Value.RefreshToken.Should().Be("refresh_token_abc");
        result.Value.User.Email.Should().Be("alice@test.com");
        result.Value.User.DisplayName.Should().Be("Alice");

        _userRepositoryMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterUser_WhenEmailAlreadyExists_ShouldThrowUserAlreadyExistsException()
    {
        // Arrange
        var existingUser = new User("alice@test.com", "hash", "Alice");
        _userRepositoryMock.Setup(r => r.GetByEmailAsync("alice@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        var handler = new RegisterUserCommandHandler(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _jwtTokenGeneratorMock.Object,
            _unitOfWorkMock.Object);

        var command = new RegisterUserCommand("alice@test.com", "Password123!", "Alice");

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<UserAlreadyExistsException>();
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnTokens()
    {
        // Arrange
        var user = new User("bob@test.com", "valid_hash", "Bob");
        _userRepositoryMock.Setup(r => r.GetByEmailAsync("bob@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock.Setup(p => p.VerifyPassword("Password123!", "valid_hash"))
            .Returns(true);

        var handler = new LoginCommandHandler(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _jwtTokenGeneratorMock.Object,
            _unitOfWorkMock.Object);

        var command = new LoginCommand("bob@test.com", "Password123!");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.AccessToken.Should().Be("jwt_access_token");
        result.Value.User.DisplayName.Should().Be("Bob");
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldThrowInvalidCredentialsException()
    {
        // Arrange
        var user = new User("bob@test.com", "valid_hash", "Bob");
        _userRepositoryMock.Setup(r => r.GetByEmailAsync("bob@test.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);
        _passwordHasherMock.Setup(p => p.VerifyPassword("WrongPassword", "valid_hash"))
            .Returns(false);

        var handler = new LoginCommandHandler(
            _userRepositoryMock.Object,
            _passwordHasherMock.Object,
            _jwtTokenGeneratorMock.Object,
            _unitOfWorkMock.Object);

        var command = new LoginCommand("bob@test.com", "WrongPassword");

        // Act
        var act = () => handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidCredentialsException>();
    }

    [Fact]
    public async Task RefreshToken_WithValidToken_ShouldRotateToken()
    {
        // Arrange
        var user = new User("charlie@test.com", "hash", "Charlie");
        user.AddRefreshToken("active_refresh_token", DateTime.UtcNow.AddDays(7));

        _userRepositoryMock.Setup(r => r.GetByRefreshTokenAsync("active_refresh_token", It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        var handler = new RefreshTokenCommandHandler(
            _userRepositoryMock.Object,
            _jwtTokenGeneratorMock.Object,
            _unitOfWorkMock.Object);

        var command = new RefreshTokenCommand("active_refresh_token");

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.RefreshToken.Should().Be("refresh_token_abc");
        user.RefreshTokens.First(r => r.Token == "active_refresh_token").IsRevoked.Should().BeTrue();
        user.RefreshTokens.Should().HaveCount(2);
    }
}
