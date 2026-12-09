using FluentAssertions;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using Xunit;

namespace NGO.PMS.Monitoring.Tests;

public sealed class SeverityClassifierTests
{
    [Fact]
    public void Classify_OutOfMemoryException_ReturnsCritical()
    {
        var dto = new SystemEventDto
        {
            EventCategory = SystemEventCategory.Exception,
            ExceptionType = "System.OutOfMemoryException",
            Module = "Projects"
        };

        SeverityClassifier.Classify(dto).Should().Be(IncidentSeverity.Critical);
    }

    [Fact]
    public void Classify_Http500_ReturnsHigh()
    {
        var dto = new SystemEventDto
        {
            EventCategory = SystemEventCategory.HttpError,
            HttpStatusCode = 500,
            Module = "Projects"
        };

        SeverityClassifier.Classify(dto).Should().Be(IncidentSeverity.High);
    }

    [Fact]
    public void Classify_FinancialModuleMediumException_EscalatesToHigh()
    {
        var dto = new SystemEventDto
        {
            EventCategory = SystemEventCategory.Exception,
            ExceptionType = "System.Net.Http.HttpRequestException",
            Module = "FundAccounting"
        };

        SeverityClassifier.Classify(dto).Should().Be(IncidentSeverity.High);
    }

    [Fact]
    public void Classify_SlowQuery_ReturnsLow()
    {
        var dto = new SystemEventDto
        {
            EventCategory = SystemEventCategory.SlowQuery,
            Module = "Reporting"
        };

        SeverityClassifier.Classify(dto).Should().Be(IncidentSeverity.Low);
    }
}
