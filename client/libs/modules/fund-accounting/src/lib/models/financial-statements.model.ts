export interface TrialBalanceRowDto {
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: number;
  totalDebit: number;
  totalCredit: number;
  netBalance: number;
}

export interface TrialBalanceDto {
  asOfDate: string;
  grandTotalDebit: number;
  grandTotalCredit: number;
  isBalanced: boolean;
  rows: TrialBalanceRowDto[];
}

export interface StatementLineDto {
  accountId: string;
  accountCode: string;
  accountName: string;
  amount: number;
}

export interface IncomeAndExpenditureDto {
  fromDate: string;
  toDate: string;
  revenueLines: StatementLineDto[];
  expenseLines: StatementLineDto[];
  totalRevenue: number;
  totalExpenses: number;
  netSurplusOrDeficit: number;
}

export interface BalanceSheetDto {
  asOfDate: string;
  assetLines: StatementLineDto[];
  liabilityLines: StatementLineDto[];
  netAssetLines: StatementLineDto[];
  totalAssets: number;
  totalLiabilities: number;
  totalNetAssets: number;
  currentSurplusOrDeficit: number;
  totalLiabilitiesAndNetAssets: number;
  isBalanced: boolean;
}

export interface PayableBillDto {
  id: string;
  billNumber: string;
  vendorName: string;
  billDate: string;
  dueDate: string;
  amount: number;
  paidAmount: number;
  balanceDue: number;
  currencyCode: string;
  description: string;
  status: number;
}

export interface ReceivableInvoiceDto {
  id: string;
  invoiceNumber: string;
  payerName: string;
  invoiceDate: string;
  dueDate: string;
  amount: number;
  receivedAmount: number;
  balanceDue: number;
  currencyCode: string;
  description: string;
  status: number;
}
