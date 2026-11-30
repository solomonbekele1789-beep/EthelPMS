export enum TravelType {
  DomesticField = 1,
  DomesticRegional = 2,
  International = 3,
}

export enum TravelRequestStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  AdvanceIssued = 4,
  Completed = 5,
  Settled = 6,
  Rejected = 7,
  Cancelled = 8,
}

export enum TransportMode {
  OrganizationVehicle = 1,
  DomesticFlight = 2,
  InternationalFlight = 3,
  PublicTransport = 4,
  Rental = 5,
}

export enum SettlementStatus {
  Draft = 1,
  Submitted = 2,
  Approved = 3,
  ReimbursedOrRefunded = 4,
}

export interface PerDiemRate {
  id: string;
  code: string;
  locationName: string;
  travelType: TravelType;
  dailyLodgingRate: number;
  dailyMealRate: number;
  dailyIncidentalRate: number;
  totalDailyRate: number;
  currencyCode: string;
  effectiveFrom: string;
  effectiveTo?: string;
  isActive: boolean;
}

export interface TravelRequest {
  id: string;
  requestNumber: string;
  employeeId: string;
  userId: string;
  projectId?: string;
  fundCodeId?: string;
  travelType: TravelType;
  transportMode: TransportMode;
  origin: string;
  destination: string;
  departureDate: string;
  returnDate: string;
  totalDays: number;
  purpose: string;
  estimatedPerDiem: number;
  estimatedTransportCost: number;
  totalEstimatedCost: number;
  requestedAdvanceAmount: number;
  currencyCode: string;
  status: TravelRequestStatus;
  approvedBy?: string;
  approvedAt?: string;
  rejectionReason?: string;
}

export interface TravelAdvance {
  id: string;
  advanceNumber: string;
  travelRequestId: string;
  employeeId: string;
  amountIssued: number;
  currencyCode: string;
  issuedDate: string;
  cashTransactionId?: string;
  isSettled: boolean;
}

export interface SettlementLineItem {
  id: string;
  expenseDate: string;
  category: string;
  description: string;
  amount: number;
  receiptDocumentId?: string;
}

export interface ExpenseSettlement {
  id: string;
  settlementNumber: string;
  travelRequestId: string;
  travelAdvanceId?: string;
  actualPerDiem: number;
  actualTransport: number;
  actualLodging: number;
  otherExpenses: number;
  totalActualExpense: number;
  advanceDeducted: number;
  netPayableToEmployee: number;
  netRefundableByEmployee: number;
  status: SettlementStatus;
  approvedBy?: string;
  approvedAt?: string;
  lineItems: SettlementLineItem[];
}

export interface MissionReport {
  id: string;
  travelRequestId: string;
  submittedByUserId: string;
  submittedAt: string;
  executiveSummary: string;
  keyActivitiesCompleted: string;
  challengesAndRisks: string;
  followUpActions: string;
  attachmentDocumentId?: string;
}
