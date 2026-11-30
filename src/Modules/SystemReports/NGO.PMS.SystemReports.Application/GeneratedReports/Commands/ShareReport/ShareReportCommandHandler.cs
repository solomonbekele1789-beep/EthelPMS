using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.SystemReports;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Exceptions;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SystemReports.Application.Abstractions;

namespace NGO.PMS.SystemReports.Application.GeneratedReports.Commands.ShareReport;

public class ShareReportCommandHandler : IRequestHandler<ShareReportCommand>
{
    private readonly ISystemReportsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ShareReportCommandHandler(
        ISystemReportsDbContext db,
        ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ShareReportCommand request, CancellationToken ct)
    {
        var report = await _db.GeneratedReports
            .Include(r => r.ReportTemplate)
            .FirstOrDefaultAsync(r => r.Id == request.GeneratedReportId, ct)
            ?? throw new NotFoundException("GeneratedReport", request.GeneratedReportId);

        if (request.RecipientUserIds is null || request.RecipientUserIds.Count == 0)
            return; // Nothing to do

        var title = report.ReportTemplate?.Name ?? report.FileName;

        // Publish via outbox so the Notifications module creates in-app notifications
        // for each recipient without a direct cross-module dependency.
        var integrationEvent = new ReportSharedIntegrationEvent
        {
            GeneratedReportId = report.Id,
            ReportTitle       = title,
            RecipientUserIds  = request.RecipientUserIds,
            SharedByUserId    = _currentUser.UserId,
            OrganizationId    = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
        await _db.SaveChangesAsync(ct);
    }
}
