using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Donors;
using NGO.PMS.Contracts.IntegrationEvents.Feedback;
using NGO.PMS.Contracts.IntegrationEvents.Identity;
using NGO.PMS.Contracts.IntegrationEvents.Partnerships;
using NGO.PMS.Contracts.IntegrationEvents.Planning;
using NGO.PMS.Contracts.IntegrationEvents.Procurement;
using NGO.PMS.Contracts.IntegrationEvents.Reporting;
using NGO.PMS.Notifications.Application.Abstractions;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

public sealed class FeedbackEscalatedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<FeedbackEscalatedIntegrationEvent>
{
    public Task Handle(FeedbackEscalatedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "feedback.escalated",
            Title: "Urgent: Safeguarding / Feedback Escalated",
            Body: $"Feedback item {e.FeedbackItemId} was escalated. Reason: {e.Reason}",
            SendEmail: true,
            SendSms: true,
            IsMandatory: true,
            IsUrgent: true), ct);
}

public sealed class RoleChangedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<RoleChangedIntegrationEvent>
{
    public Task Handle(RoleChangedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: e.UserId,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "identity.role_changed",
            Title: "Security Alert: Role Assignment Changed",
            Body: $"Roles {e.ChangeType}: {string.Join(", ", e.RoleNames)}. If you did not expect this, contact your administrator immediately.",
            SendEmail: true,
            SendSms: true,
            IsMandatory: true,
            IsUrgent: true), ct);
}

public sealed class PurchaseOrderApprovedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<PurchaseOrderApprovedIntegrationEvent>
{
    public Task Handle(PurchaseOrderApprovedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.TenantId != Guid.Empty ? e.TenantId : (e.OrganizationId == Guid.Empty ? null : e.OrganizationId),
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "procurement.po_approved",
            Title: "Purchase Order Approved",
            Body: $"Purchase Order {e.PurchaseOrderId} for {e.Currency} {e.TotalAmount:N2} has been approved.",
            SendEmail: true,
            SendSms: false), ct);
}

public sealed class PaymentApprovedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<PaymentApprovedIntegrationEvent>
{
    public Task Handle(PaymentApprovedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "procurement.payment_approved",
            Title: "Payment Request Approved",
            Body: $"Payment request {e.PaymentRequestId} for {e.Amount:N2} has been approved for disbursement.",
            SendEmail: true,
            SendSms: true,
            IsUrgent: true), ct);
}

public sealed class DisbursementCreatedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<DisbursementCreatedIntegrationEvent>
{
    public Task Handle(DisbursementCreatedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "partnerships.disbursement_created",
            Title: "Sub-Grantee Disbursement Initiated",
            Body: $"Disbursement {e.DisbursementId} of {e.Currency} {e.Amount:N2} has been created.",
            SendEmail: true,
            SendSms: true), ct);
}

public sealed class ComplianceStatusChangedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<ComplianceStatusChangedIntegrationEvent>
{
    public Task Handle(ComplianceStatusChangedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "donors.compliance_changed",
            Title: "Grant Compliance Status Changed",
            Body: $"Grant {e.GrantId} compliance status changed from {e.OldStatus} to {e.NewStatus}.",
            SendEmail: true,
            SendSms: string.Equals(e.NewStatus, "Red", StringComparison.OrdinalIgnoreCase),
            IsUrgent: string.Equals(e.NewStatus, "Red", StringComparison.OrdinalIgnoreCase)), ct);
}

public sealed class ReportSubmittedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<ReportSubmittedIntegrationEvent>
{
    public Task Handle(ReportSubmittedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "reporting.submitted",
            Title: $"{e.ReportType} Report Submitted",
            Body: $"A {e.ReportType} report ({e.ReportId}) has been submitted for review.",
            SendEmail: true,
            SendSms: false), ct);
}

public sealed class ReportApprovedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<ReportApprovedIntegrationEvent>
{
    public Task Handle(ReportApprovedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: e.ApprovedBy == Guid.Empty ? null : e.ApprovedBy,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "reporting.approved",
            Title: "Report Approved",
            Body: $"Report {e.ReportId} has received final approval.",
            SendEmail: true,
            SendSms: false), ct);
}

public sealed class AnnualPlanApprovedNotificationHandler(
    INotificationDeliveryDispatcher dispatcher) : INotificationHandler<AnnualPlanApprovedIntegrationEvent>
{
    public Task Handle(AnnualPlanApprovedIntegrationEvent e, CancellationToken ct) =>
        dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: e.OrganizationId == Guid.Empty ? null : e.OrganizationId,
            NotificationId: null,
            RecipientUserId: null,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: "planning.annual_plan_approved",
            Title: $"FY{e.FiscalYear} Annual Plan Approved",
            Body: $"Annual Plan {e.PlanId} for fiscal year {e.FiscalYear} has been approved.",
            SendEmail: true,
            SendSms: false), ct);
}
