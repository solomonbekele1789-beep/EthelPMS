import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';
import {
  AdministrationSummaryDto,
  AdminServiceRequestDto,
  OfficeFacilityDto,
  OfficeSupplyItemDto,
} from '../models/administration.model';

@Injectable({ providedIn: 'root' })
export class AdministrationService {
  private readonly api = inject(ApiService);

  getSummary(): Observable<AdministrationSummaryDto> {
    return this.api.get<AdministrationSummaryDto>('/administration/summary');
  }

  listFacilities(): Observable<OfficeFacilityDto[]> {
    return this.api.get<OfficeFacilityDto[]>('/administration/facilities');
  }

  createFacility(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/administration/facilities', payload);
  }

  listSupplies(): Observable<OfficeSupplyItemDto[]> {
    return this.api.get<OfficeSupplyItemDto[]>('/administration/supplies');
  }

  createSupply(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/administration/supplies', payload);
  }

  adjustSupply(itemId: string, quantity: number, isIssue: boolean): Observable<void> {
    return this.api.post<void>(`/administration/supplies/${itemId}/adjust`, { itemId, quantity, isIssue });
  }

  listRequests(): Observable<AdminServiceRequestDto[]> {
    return this.api.get<AdminServiceRequestDto[]>('/administration/requests');
  }

  createRequest(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/administration/requests', payload);
  }

  approveRequest(id: string): Observable<void> {
    return this.api.post<void>(`/administration/requests/${id}/approve`, {});
  }

  completeRequest(requestId: string): Observable<void> {
    return this.api.post<void>(`/administration/requests/${requestId}/complete`, { requestId });
  }
}
