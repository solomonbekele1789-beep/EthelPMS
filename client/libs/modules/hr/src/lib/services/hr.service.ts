import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';
import {
  DepartmentDto,
  EmployeeDto,
  EmploymentContractDto,
  HrSummaryDto,
  LeaveRequestDto,
  PositionDto,
} from '../models/hr.model';

@Injectable({ providedIn: 'root' })
export class HrService {
  private readonly api = inject(ApiService);

  getSummary(): Observable<HrSummaryDto> {
    return this.api.get<HrSummaryDto>('/hr/summary');
  }

  listDepartments(): Observable<DepartmentDto[]> {
    return this.api.get<DepartmentDto[]>('/hr/departments');
  }

  createDepartment(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/hr/departments', payload);
  }

  listPositions(): Observable<PositionDto[]> {
    return this.api.get<PositionDto[]>('/hr/positions');
  }

  createPosition(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/hr/positions', payload);
  }

  listEmployees(): Observable<EmployeeDto[]> {
    return this.api.get<EmployeeDto[]>('/hr/employees');
  }

  createEmployee(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/hr/employees', payload);
  }

  terminateEmployee(employeeId: string): Observable<void> {
    return this.api.post<void>(`/hr/employees/${employeeId}/terminate`, {
      employeeId,
      terminationDate: new Date().toISOString(),
    });
  }

  listContracts(): Observable<EmploymentContractDto[]> {
    return this.api.get<EmploymentContractDto[]>('/hr/contracts');
  }

  createContract(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/hr/contracts', payload);
  }

  activateContract(id: string): Observable<void> {
    return this.api.post<void>(`/hr/contracts/${id}/activate`, {});
  }

  listLeaveRequests(): Observable<LeaveRequestDto[]> {
    return this.api.get<LeaveRequestDto[]>('/hr/leave-requests');
  }

  submitLeaveRequest(payload: Record<string, unknown>): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/hr/leave-requests', payload);
  }

  approveLeave(id: string): Observable<void> {
    return this.api.post<void>(`/hr/leave-requests/${id}/approve`, {});
  }

  rejectLeave(leaveRequestId: string): Observable<void> {
    return this.api.post<void>(`/hr/leave-requests/${leaveRequestId}/reject`, { leaveRequestId });
  }
}
