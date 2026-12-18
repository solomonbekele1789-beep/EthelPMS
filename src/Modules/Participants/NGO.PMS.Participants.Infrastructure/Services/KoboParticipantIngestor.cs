using System.Globalization;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.Services;
using NGO.PMS.Participants.Application.Abstractions;
using NGO.PMS.Participants.Domain.Entities;
using NGO.PMS.Participants.Domain.Enums;

namespace NGO.PMS.Participants.Infrastructure.Services;

public sealed class KoboParticipantIngestor : IKoboRecordIngestor
{
    private readonly IParticipantsDbContext _db;

    public string TargetModule => "Participants";

    public KoboParticipantIngestor(IParticipantsDbContext db)
    {
        _db = db;
    }

    public async Task<KoboIngestItemResult> IngestAsync(KoboIngestRequest request, CancellationToken ct = default)
    {
        var fields = request.Fields;
        var firstName = GetString(fields, "firstName");
        var lastName = GetString(fields, "lastName");

        if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
        {
            return new KoboIngestItemResult(false, false, null, "Mapped fields 'firstName' and 'lastName' are required.");
        }

        var middleName = GetString(fields, "middleName");
        var phone = GetString(fields, "phone");
        var idNumber = GetString(fields, "idNumber");
        var email = GetString(fields, "email");
        var region = GetString(fields, "region");
        var zone = GetString(fields, "zone");
        var woreda = GetString(fields, "woreda");
        var kebele = GetString(fields, "kebele");
        var address = GetString(fields, "address");
        var koboTag = $"KOBO-{request.ExternalSubmissionId}";
        var effectiveIdNumber = string.IsNullOrWhiteSpace(idNumber) ? koboTag : idNumber;

        // Deduplicate by Kobo tag / IdNumber or (FirstName + LastName + Phone)
        var duplicate = await _db.Participants.AnyAsync(p =>
            p.IdNumber == koboTag ||
            (!string.IsNullOrWhiteSpace(idNumber) && p.IdNumber == idNumber) ||
            (!string.IsNullOrWhiteSpace(phone) &&
             p.FirstName == firstName.Trim() &&
             p.LastName == lastName.Trim() &&
             p.Phone == phone),
            ct);

        if (duplicate)
        {
            return new KoboIngestItemResult(false, true, null, $"Participant already exists for submission {request.ExternalSubmissionId}.");
        }

        var gender = ParseGender(GetString(fields, "gender"));
        DateOnly? dob = null;
        var dobRaw = GetString(fields, "dateOfBirth");
        if (!string.IsNullOrWhiteSpace(dobRaw) &&
            DateOnly.TryParse(dobRaw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDob))
        {
            dob = parsedDob;
        }

        var sequenceNumber = await _db.Participants.CountAsync(ct) + 1;
        var code = $"ETHEL-P-{sequenceNumber:D6}";

        var participant = Participant.Create(
            firstName,
            lastName,
            gender,
            code,
            request.OrganizationId,
            middleName,
            dob,
            effectiveIdNumber,
            phone);

        if (!string.IsNullOrWhiteSpace(email))
        {
            participant.UpdateProfile(firstName, lastName, middleName, gender, dob, phone, email, effectiveIdNumber);
        }

        if (!string.IsNullOrWhiteSpace(region) ||
            !string.IsNullOrWhiteSpace(zone) ||
            !string.IsNullOrWhiteSpace(woreda) ||
            !string.IsNullOrWhiteSpace(kebele) ||
            !string.IsNullOrWhiteSpace(address))
        {
            participant.UpdateAddress(region, zone, woreda, kebele, address);
        }

        _db.Participants.Add(participant);

        var projectIdRaw = GetString(fields, "projectId");
        if (Guid.TryParse(projectIdRaw, out var projectId) && projectId != Guid.Empty)
        {
            var cohortName = GetString(fields, "cohortName");
            var enrollment = ParticipantEnrollment.Create(participant.Id, projectId, request.OrganizationId, cohortName);
            _db.ParticipantEnrollments.Add(enrollment);
        }

        await _db.SaveChangesAsync(ct);
        return new KoboIngestItemResult(true, false, participant.Id.ToString());
    }

    private static string? GetString(IReadOnlyDictionary<string, string?> fields, string key)
        => fields.TryGetValue(key, out var val) && !string.IsNullOrWhiteSpace(val) ? val.Trim() : null;

    private static Gender ParseGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return Gender.Other;

        var normalized = raw.Trim().ToLowerInvariant();
        return normalized switch
        {
            "male" or "m" or "1" => Gender.Male,
            "female" or "f" or "2" => Gender.Female,
            _ => Enum.TryParse<Gender>(raw.Trim(), true, out var g) ? g : Gender.Other
        };
    }
}
