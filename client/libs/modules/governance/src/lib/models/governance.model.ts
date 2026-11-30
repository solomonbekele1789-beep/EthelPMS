export type BoardMemberRole = 1 | 2 | 3 | 4 | 5 | 6;
export type MeetingType = 1 | 2 | 3 | 4;
export type MeetingStatus = 1 | 2 | 3 | 4;
export type ResolutionStatus = 1 | 2 | 3 | 4 | 5;
export type PolicyStatus = 1 | 2 | 3 | 4;
export type ComplianceFilingType = 1 | 2 | 3 | 4 | 5 | 6 | 7;
export type ComplianceStatus = 1 | 2 | 3 | 4 | 5;

export interface BoardMemberDto {
  id: string;
  fullName: string;
  email?: string;
  phone?: string;
  role: BoardMemberRole;
  termStartDate: string;
  termEndDate?: string;
  conflictOfInterestDeclared: boolean;
  coiDeclaredAt?: string;
  isActive: boolean;
  notes?: string;
}

export interface GovernanceMeetingDto {
  id: string;
  title: string;
  meetingType: MeetingType;
  meetingDate: string;
  location?: string;
  quorumRequired: number;
  attendeesCount: number;
  quorumMet: boolean;
  agenda?: string;
  minutesSummary?: string;
  status: MeetingStatus;
}

export interface BoardResolutionDto {
  id: string;
  resolutionNumber: string;
  meetingId?: string;
  title: string;
  description: string;
  votesFor: number;
  votesAgainst: number;
  votesAbstained: number;
  status: ResolutionStatus;
  effectiveDate?: string;
}

export interface OrganizationalPolicyDto {
  id: string;
  policyCode: string;
  title: string;
  category: string;
  version: string;
  effectiveDate: string;
  nextReviewDate?: string;
  status: PolicyStatus;
  summary?: string;
}

export interface ComplianceFilingDto {
  id: string;
  title: string;
  filingType: ComplianceFilingType;
  regulatoryBody: string;
  fiscalYear: number;
  dueDate: string;
  submittedDate?: string;
  referenceNumber?: string;
  status: ComplianceStatus;
  notes?: string;
}

export interface GovernanceSummaryDto {
  activeBoardMembers: number;
  scheduledMeetings: number;
  passedResolutions: number;
  activePolicies: number;
  upcomingFilings: number;
  overdueFilings: number;
}

export interface ActionItemDto {
  id: string;
  governanceMeetingId: string;
  meetingTitle?: string;
  title: string;
  description?: string;
  assignedToUserId?: string;
  dueDate?: string;
  isCompleted: boolean;
  completedAt?: string;
  isOverdue: boolean;
}
