using FluentAssertions;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using Xunit;

namespace NGO.PMS.Monitoring.Tests;

public sealed class RecommendationEngineTests
{
    [Fact]
    public void GetRecommendations_DbUpdateConcurrencyException_ReturnsSpecificAdvice()
    {
        var dto = new SystemEventDto
        {
            ExceptionType = "Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException",
            EventCategory = SystemEventCategory.DbError,
            Module = "Projects"
        };

        var (emergency, permanent) = RecommendationEngine.GetRecommendations(dto);

        emergency.Should().Contain("Reload");
        permanent.Should().Contain("concurrency");
    }

    [Fact]
    public void GetRecommendations_UnknownException_FallsBackToGenericAdvice()
    {
        var dto = new SystemEventDto
        {
            ExceptionType = "Custom.UnmappedException",
            EventCategory = SystemEventCategory.Exception,
            Module = "Tasks"
        };

        var (emergency, permanent) = RecommendationEngine.GetRecommendations(dto);

        emergency.Should().NotBeNullOrWhiteSpace();
        permanent.Should().NotBeNullOrWhiteSpace();
    }
}
