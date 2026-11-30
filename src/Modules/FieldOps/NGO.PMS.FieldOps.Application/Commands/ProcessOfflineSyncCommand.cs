using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.FieldOps.Application.Contracts;
using NGO.PMS.FieldOps.Domain.Entities;
using NGO.PMS.FieldOps.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;
using System.Text.Json;

namespace NGO.PMS.FieldOps.Application.Commands;

public record ProcessOfflineSyncCommand(
    Guid BatchId,
    string DeviceId,
    EntityType EntityType,
    string PayloadJson,
    DateTime ClientCreatedAt) : IRequest<Guid>;

public class ProcessOfflineSyncCommandValidator : AbstractValidator<ProcessOfflineSyncCommand>
{
    public ProcessOfflineSyncCommandValidator()
    {
        RuleFor(x => x.BatchId).NotEmpty();
        RuleFor(x => x.DeviceId).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PayloadJson).NotEmpty();
    }
}

public class ProcessOfflineSyncCommandHandler : IRequestHandler<ProcessOfflineSyncCommand, Guid>
{
    private readonly IFieldOpsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ProcessOfflineSyncCommandHandler(IFieldOpsDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(ProcessOfflineSyncCommand request, CancellationToken cancellationToken)
    {
        var existingBatch = await _db.OfflineSyncBatches
            .FirstOrDefaultAsync(b => b.BatchId == request.BatchId, cancellationToken);

        if (existingBatch != null)
        {
            return existingBatch.Id;
        }

        var batch = OfflineSyncBatch.Create(
            request.BatchId,
            request.DeviceId,
            _currentUser.UserId,
            request.EntityType,
            request.PayloadJson,
            request.ClientCreatedAt,
            _currentUser.OrganizationId);

        try
        {
            await ProcessBatchAsync(batch, cancellationToken);
            batch.MarkAsApplied();
        }
        catch (Exception ex)
        {
            batch.MarkAsFailed(ex.Message);
        }

        _db.OfflineSyncBatches.Add(batch);
        await _db.SaveChangesAsync(cancellationToken);

        return batch.Id;
    }

    private async Task ProcessBatchAsync(OfflineSyncBatch batch, CancellationToken cancellationToken)
    {
        switch (batch.EntityType)
        {
            case EntityType.FieldReport:
                await ProcessFieldReportAsync(batch, cancellationToken);
                break;
            case EntityType.FieldVisit:
                await ProcessFieldVisitAsync(batch, cancellationToken);
                break;
            default:
                throw new NotSupportedException($"Entity type {batch.EntityType} is not supported for offline sync.");
        }
    }

    private async Task ProcessFieldReportAsync(OfflineSyncBatch batch, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Deserialize<FieldReportSyncPayload>(batch.PayloadJson);
        if (payload == null)
            throw new InvalidOperationException("Invalid field report payload.");

        var report = FieldReport.Create(
            payload.ProjectId,
            batch.UserId,
            payload.ReportDate,
            payload.BeneficiariesReached,
            payload.ActivitiesObserved,
            batch.OrganizationId,
            payload.FieldVisitId,
            payload.Challenges,
            payload.ImmediateActions,
            payload.PhotoDocumentIdsJson);

        _db.FieldReports.Add(report);
    }

    private async Task ProcessFieldVisitAsync(OfflineSyncBatch batch, CancellationToken cancellationToken)
    {
        await Task.CompletedTask;
    }
}

public record FieldReportSyncPayload(
    Guid ProjectId,
    DateTime ReportDate,
    int BeneficiariesReached,
    string ActivitiesObserved,
    Guid? FieldVisitId = null,
    string? Challenges = null,
    string? ImmediateActions = null,
    string? PhotoDocumentIdsJson = null);
