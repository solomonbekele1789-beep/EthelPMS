using FluentAssertions;
using NGO.PMS.Monitoring.Application.Services;
using Xunit;

namespace NGO.PMS.Monitoring.Tests;

public sealed class ErrorFingerprinterTests
{
    [Fact]
    public void Compute_ReturnsSameHash_ForSameExceptionModuleAndEndpoint()
    {
        var fp1 = ErrorFingerprinter.Compute("System.InvalidOperationException", "Projects", "/api/v1/projects");
        var fp2 = ErrorFingerprinter.Compute("System.InvalidOperationException", "Projects", "/api/v1/projects");

        fp1.Should().Be(fp2);
        fp1.Should().HaveLength(32);
    }

    [Fact]
    public void Compute_ReturnsDifferentHash_WhenEndpointDiffers()
    {
        var fp1 = ErrorFingerprinter.Compute("System.InvalidOperationException", "Projects", "/api/v1/projects");
        var fp2 = ErrorFingerprinter.Compute("System.InvalidOperationException", "Projects", "/api/v1/donors");

        fp1.Should().NotBe(fp2);
    }
}
