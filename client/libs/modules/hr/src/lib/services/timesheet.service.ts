import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Timesheet, AttendanceRecord, PublicHoliday, PayrollAllocationExport } from '../models/timesheet.model';

@Injectable({ providedIn: 'root' })
export class TimesheetService {
  private readonly baseUrl = '/api/v1/hr';

  constructor(private http: HttpClient) {}

  // Timesheets
  getTimesheets(params?: { employeeId?: string; status?: string; startDate?: string; endDate?: string }): Observable<Timesheet[]> {
    let httpParams = new HttpParams();
    if (params?.employeeId) httpParams = httpParams.set('employeeId', params.employeeId);
    if (params?.status) httpParams = httpParams.set('status', params.status);
    if (params?.startDate) httpParams = httpParams.set('startDate', params.startDate);
    if (params?.endDate) httpParams = httpParams.set('endDate', params.endDate);

    return this.http.get<Timesheet[]>(`${this.baseUrl}/timesheets`, { params: httpParams });
  }

  getTimesheetById(id: string): Observable<Timesheet> {
    return this.http.get<Timesheet>(`${this.baseUrl}/timesheets/${id}`);
  }

  createTimesheet(timesheet: Partial<Timesheet>): Observable<string> {
    return this.http.post<string>(`${this.baseUrl}/timesheets`, timesheet);
  }

  submitTimesheet(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/timesheets/${id}/submit`, {});
  }

  approveTimesheet(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/timesheets/${id}/approve`, {});
  }

  rejectTimesheet(id: string, reason: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/timesheets/${id}/reject`, { reason });
  }

  // Attendance
  getAttendanceRecords(params?: { employeeId?: string; startDate?: string; endDate?: string }): Observable<AttendanceRecord[]> {
    let httpParams = new HttpParams();
    if (params?.employeeId) httpParams = httpParams.set('employeeId', params.employeeId);
    if (params?.startDate) httpParams = httpParams.set('startDate', params.startDate);
    if (params?.endDate) httpParams = httpParams.set('endDate', params.endDate);

    return this.http.get<AttendanceRecord[]>(`${this.baseUrl}/attendance`, { params: httpParams });
  }

  recordAttendance(attendance: Partial<AttendanceRecord>): Observable<string> {
    return this.http.post<string>(`${this.baseUrl}/attendance`, attendance);
  }

  // Public Holidays
  getPublicHolidays(year?: number): Observable<PublicHoliday[]> {
    const params = year ? new HttpParams().set('year', year.toString()) : undefined;
    return this.http.get<PublicHoliday[]>(`${this.baseUrl}/holidays`, { params });
  }

  createPublicHoliday(holiday: Partial<PublicHoliday>): Observable<string> {
    return this.http.post<string>(`${this.baseUrl}/holidays`, holiday);
  }

  // Payroll Allocation Export
  exportPayrollAllocation(year: number, month: number): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/payroll-allocation/export/csv`, {
      params: new HttpParams().set('year', year.toString()).set('month', month.toString()),
      responseType: 'blob'
    });
  }

  getPayrollAllocationData(year: number, month: number): Observable<PayrollAllocationExport[]> {
    return this.http.get<PayrollAllocationExport[]>(`${this.baseUrl}/payroll-allocation`, {
      params: new HttpParams().set('year', year.toString()).set('month', month.toString())
    });
  }
}
