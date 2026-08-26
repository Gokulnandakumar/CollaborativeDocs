using CollaborativeDocs.Domain.Common;
using FluentAssertions;
using NetArchTest.Rules;
using Xunit;

namespace CollaborativeDocs.ArchitectureTests;

public class CleanArchitectureTests
{
    private const string DomainNamespace = "CollaborativeDocs.Domain";
    private const string ApplicationNamespace = "CollaborativeDocs.Application";
    private const string InfrastructureNamespace = "CollaborativeDocs.Infrastructure";
    private const string ApiNamespace = "CollaborativeDocs.Api";

    [Fact]
    public void Domain_ShouldNotHaveDependencyOnOtherProjects()
    {
        // Arrange
        var assembly = typeof(BaseEntity).Assembly;

        var otherProjects = new[]
        {
            ApplicationNamespace,
            InfrastructureNamespace,
            ApiNamespace
        };

        // Act
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(otherProjects)
            .GetResult();

        // Assert
        result.IsSuccessful.Should().BeTrue("Domain layer must remain pure and free from Application/Infrastructure/Api dependencies.");
    }

    [Fact]
    public void Application_ShouldNotHaveDependencyOnInfrastructureOrApi()
    {
        // Arrange
        var assembly = typeof(CollaborativeDocs.Application.DependencyInjection).Assembly;

        var forbiddenProjects = new[]
        {
            InfrastructureNamespace,
            ApiNamespace
        };

        // Act
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOnAny(forbiddenProjects)
            .GetResult();

        // Assert
        result.IsSuccessful.Should().BeTrue("Application layer must not depend on Infrastructure or Presentation (Api).");
    }

    [Fact]
    public void Infrastructure_ShouldNotHaveDependencyOnApi()
    {
        // Arrange
        var assembly = typeof(CollaborativeDocs.Infrastructure.DependencyInjection).Assembly;

        // Act
        var result = Types.InAssembly(assembly)
            .ShouldNot()
            .HaveDependencyOn(ApiNamespace)
            .GetResult();

        // Assert
        result.IsSuccessful.Should().BeTrue("Infrastructure must not depend on Presentation/Api.");
    }
}
