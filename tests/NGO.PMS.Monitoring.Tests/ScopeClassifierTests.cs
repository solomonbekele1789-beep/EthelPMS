using FluentAssertions;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using NSubstitute;
using Xunit;

namespace NGO.PMS.Monitoring.Tests;

public sealed class ScopeClassifierTests
{
    [Fact]
    public async Task ClassifyAsync_ZeroTenants_ReturnsPlatform()
    {
        var counter = Substitute.For<IActiveTenantCounter>();
        var sut = new ScopeClassifier(counter);

        var scope = await sut.ClassifyAsync(0, CancellationToken.None);

        scope.Should().Be(IncidentScope.Platform);
    }

    [Fact]
    public async Task ClassifyAsync_SingleTenant_ReturnsTenantSpecific()
    {
        var counter = Substitute.For<IActiveTenantCounter>();
        counter.GetActiveCountAsync(Arg.Any<CancellationToken>()).Returns(10);
        var sut = new ScopeClassifier(counter);

        var scope = await sut.ClassifyAsync(1, CancellationToken.None);

        scope.Should().Be(IncidentScope.TenantSpecific);
    }

    [Fact]
    public async Task ClassifyAsync_TwoOfTenTenants_ReturnsMultiTenant()
    {
        var counter = Substitute.For<IActiveTenantCounter>();
        counter.GetActiveCountAsync(Arg.Any<CancellationToken>()).Returns(10);
        var sut = new ScopeClassifier(counter);

        var scope = await sut.ClassifyAsync(2, CancellationToken.None);

        scope.Should().Be(IncidentScope.MultiTenant);
    }

    [Fact]
    public async Task ClassifyAsync_HalfOrMoreActiveTenants_ReturnsPlatform()
    {
        var counter = Substitute.For<IActiveTenantCounter>();
        counter.GetActiveCountAsync(Arg.Any<CancellationToken>()).Returns(10);
        var sut = new ScopeClassifier(counter);

        var scope = await sut.ClassifyAsync(5, CancellationToken.None);

        scope.Should().Be(IncidentScope.Platform);
    }
}
