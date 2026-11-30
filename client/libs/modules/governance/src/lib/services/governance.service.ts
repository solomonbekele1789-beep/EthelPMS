import { Injectable, inject } from '@angular/core';
import { HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';
import {
  ActionItemDto,
  BoardMemberDto,
  BoardResolutionDto,
  ComplianceFilingDto,
  GovernanceMeetingDto,
  GovernanceSummaryDto,
  OrganizationalPolicyDto,
} from '../models/governance.model';

@Injectable({ providedIn: 'root' })
export class GovernanceService {
  private readonly api = inject(ApiService);

  getSummary(): Observable<GovernanceSummaryDto> {
    return this.api.get<GovernanceSummaryDto>('/governance/board-members/summary');
  }

  listBoardMembers(isActive?: boolean): Observable<BoardMemberDto[]> {
    let params = new HttpParams();
    if (isActive != null) params = params.set('isActive', String(isActive));
    return this.api.get<BoardMemberDto[]>('/governance/board-members', params);
  }

  createBoardMember(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/governance/board-members', payload);
  }

  declareCoi(boardMemberId: string, notes?: string): Observable<void> {
    return this.api.post<void>(`/governance/board-members/${boardMemberId}/declare-coi`, { boardMemberId, notes });
  }

  deactivateBoardMember(id: string): Observable<void> {
    return this.api.post<void>(`/governance/board-members/${id}/deactivate`, {});
  }

  listMeetings(): Observable<GovernanceMeetingDto[]> {
    return this.api.get<GovernanceMeetingDto[]>('/governance/meetings');
  }

  scheduleMeeting(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/governance/meetings', payload);
  }

  listResolutions(): Observable<BoardResolutionDto[]> {
    return this.api.get<BoardResolutionDto[]>('/governance/resolutions');
  }

  createResolution(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/governance/resolutions', payload);
  }

  recordVote(resolutionId: string, votesFor: number, votesAgainst: number, votesAbstained: number): Observable<void> {
    return this.api.post<void>(`/governance/resolutions/${resolutionId}/vote`, {
      resolutionId, votesFor, votesAgainst, votesAbstained,
    });
  }

  markResolutionImplemented(resolutionId: string): Observable<void> {
    return this.api.post<void>(`/governance/resolutions/${resolutionId}/implement`, {});
  }

  listPolicies(): Observable<OrganizationalPolicyDto[]> {
    return this.api.get<OrganizationalPolicyDto[]>('/governance/policies');
  }

  createPolicy(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/governance/policies', payload);
  }

  approvePolicy(id: string): Observable<void> {
    return this.api.post<void>(`/governance/policies/${id}/approve`, {});
  }

  listComplianceFilings(fiscalYear?: number): Observable<ComplianceFilingDto[]> {
    let params = new HttpParams();
    if (fiscalYear != null) params = params.set('fiscalYear', String(fiscalYear));
    return this.api.get<ComplianceFilingDto[]>('/governance/compliance', params);
  }

  createComplianceFiling(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/governance/compliance', payload);
  }

  submitComplianceFiling(filingId: string, referenceNumber?: string): Observable<void> {
    return this.api.post<void>(`/governance/compliance/${filingId}/submit`, { filingId, referenceNumber });
  }

  approveComplianceFiling(filingId: string, notes?: string): Observable<void> {
    return this.api.post<void>(`/governance/compliance/${filingId}/approve`, { filingId, notes });
  }

  // Action Items
  listActionItems(meetingId: string): Observable<ActionItemDto[]> {
    return this.api.get<ActionItemDto[]>(`/governance/meetings/${meetingId}/action-items`);
  }

  createActionItem(meetingId: string, payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>(`/governance/meetings/${meetingId}/action-items`, {
      ...payload,
      governanceMeetingId: meetingId,
    });
  }

  completeActionItem(meetingId: string, actionItemId: string): Observable<void> {
    return this.api.post<void>(`/governance/meetings/${meetingId}/action-items/${actionItemId}/complete`, {});
  }
}
