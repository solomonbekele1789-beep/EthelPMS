using NGO.PMS.FundAccounting.Domain.Enums;

namespace NGO.PMS.FundAccounting.Application.DTOs;

public sealed record TrialBalanceRowDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    AccountType AccountType,
    decimal TotalDebit,
    decimal TotalCredit,
    decimal NetBalance);

public sealed record TrialBalanceDto(
    DateTime AsOfDate,
    Guid? FundCodeId,
    decimal GrandTotalDebit,
    decimal GrandTotalCredit,
    bool IsBalanced,
    IReadOnlyList<TrialBalanceRowDto> Rows);

public sealed record StatementLineDto(
    Guid AccountId,
    string AccountCode,
    string AccountName,
    decimal Amount);

public sealed record IncomeAndExpenditureDto(
    DateTime FromDate,
    DateTime ToDate,
    Guid? FundCodeId,
    IReadOnlyList<StatementLineDto> RevenueLines,
    IReadOnlyList<StatementLineDto> ExpenseLines,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal NetSurplusOrDeficit);

public sealed record BalanceSheetDto(
    DateTime AsOfDate,
    Guid? FundCodeId,
    IReadOnlyList<StatementLineDto> AssetLines,
    IReadOnlyList<StatementLineDto> LiabilityLines,
    IReadOnlyList<StatementLineDto> NetAssetLines,
    decimal TotalAssets,
    decimal TotalLiabilities,
    decimal TotalNetAssets,
    decimal CurrentSurplusOrDeficit,
    decimal TotalLiabilitiesAndNetAssets,
    bool IsBalanced);

public sealed record PayableBillDto(
    Guid Id,
    string BillNumber,
    string VendorName,
    DateTime BillDate,
    DateTime DueDate,
    decimal Amount,
    decimal PaidAmount,
    decimal BalanceDue,
    string CurrencyCode,
    string Description,
    SubLedgerEntryStatus Status);

public sealed record ReceivableInvoiceDto(
    Guid Id,
    string InvoiceNumber,
    string PayerName,
    DateTime InvoiceDate,
    DateTime DueDate,
    decimal Amount,
    decimal ReceivedAmount,
    decimal BalanceDue,
    string CurrencyCode,
    string Description,
    SubLedgerEntryStatus Status);
