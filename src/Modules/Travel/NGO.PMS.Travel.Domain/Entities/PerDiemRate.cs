using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Domain.Entities;

public class PerDiemRate : AuditableEntity
{
    public string Code { get; private set; } = string.Empty;
    public string LocationName { get; private set; } = string.Empty;
    public TravelType TravelType { get; private set; }
    public decimal DailyLodgingRate { get; private set; }
    public decimal DailyMealRate { get; private set; }
    public decimal DailyIncidentalRate { get; private set; }
    public decimal TotalDailyRate => DailyLodgingRate + DailyMealRate + DailyIncidentalRate;
    public string CurrencyCode { get; private set; } = "ETB";
    public DateTime EffectiveFrom { get; private set; }
    public DateTime? EffectiveTo { get; private set; }
    public bool IsActive { get; private set; }
    public Guid OrganizationId { get; private set; }

    private PerDiemRate() { }

    public static PerDiemRate Create(
        string code,
        string locationName,
        TravelType travelType,
        decimal dailyLodgingRate,
        decimal dailyMealRate,
        decimal dailyIncidentalRate,
        string currencyCode,
        DateTime effectiveFrom,
        DateTime? effectiveTo,
        Guid organizationId)
    {
        var rate = new PerDiemRate
        {
            Id = Guid.NewGuid(),
            Code = code,
            LocationName = locationName,
            TravelType = travelType,
            DailyLodgingRate = dailyLodgingRate,
            DailyMealRate = dailyMealRate,
            DailyIncidentalRate = dailyIncidentalRate,
            CurrencyCode = currencyCode,
            EffectiveFrom = effectiveFrom,
            EffectiveTo = effectiveTo,
            IsActive = true,
            OrganizationId = organizationId
        };

        return rate;
    }

    public void Update(
        string locationName,
        decimal dailyLodgingRate,
        decimal dailyMealRate,
        decimal dailyIncidentalRate,
        DateTime? effectiveTo)
    {
        LocationName = locationName;
        DailyLodgingRate = dailyLodgingRate;
        DailyMealRate = dailyMealRate;
        DailyIncidentalRate = dailyIncidentalRate;
        EffectiveTo = effectiveTo;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
