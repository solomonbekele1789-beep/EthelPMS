import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  TravelRequest,
  TravelRequestStatus,
  PerDiemRate,
  ExpenseSettlement,
  MissionReport,
} from '../models';

@Injectable({
  providedIn: 'root',
})
export class TravelApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/travel';

  getTravelRequests(
    status?: TravelRequestStatus,
    employeeId?: string,
    projectId?: string
  ): Observable<TravelRequest[]> {
    let params: any = {};
    if (status !== undefined) params['status'] = status;
    if (employeeId) params['employeeId'] = employeeId;
    if (projectId) params['projectId'] = projectId;

    return this.http.get<TravelRequest[]>(`${this.baseUrl}/requests`, {
      params,
    });
  }

  createTravelRequest(request: Partial<TravelRequest>): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(`${this.baseUrl}/requests`, request);
  }

  submitTravelRequest(id: string): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(
      `${this.baseUrl}/requests/${id}/submit`,
      {}
    );
  }

  approveTravelRequest(id: string, approverId: string): Observable<TravelRequest> {
    return this.http.post<TravelRequest>(
      `${this.baseUrl}/requests/${id}/approve`,
      approverId
    );
  }

  getPerDiemRates(): Observable<PerDiemRate[]> {
    return this.http.get<PerDiemRate[]>(`${this.baseUrl}/per-diem-rates`);
  }

  getSettlements(travelRequestId?: string): Observable<ExpenseSettlement[]> {
    return this.http.get<ExpenseSettlement[]>(`${this.baseUrl}/settlements`, {
      params: travelRequestId ? { travelRequestId } : undefined,
    });
  }

  getMissionReports(travelRequestId?: string): Observable<MissionReport[]> {
    return this.http.get<MissionReport[]>(`${this.baseUrl}/mission-reports`, {
      params: travelRequestId ? { travelRequestId } : undefined,
    });
  }
}
