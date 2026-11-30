export interface Timesheet {
  id: string;
  employeeId: string;
  employeeName?: string;
  weekStartDate: string;
  weekEndDate: string;
  totalHoursWorked: number;
  status: TimesheetStatus;
  entries: TimesheetEntry[];
  submittedAt?: string;
  approvedAt?: string;
  approvedBy?: string;
}

export interface TimesheetEntry {
  id: string;
  timesheetId: string;
  projectId: string;
  projectName?: string;
  fundCodeId?: string;
  fundCode?: string;
  activityId?: string;
  activityName?: string;
  hours: number;
  date: string;
  isLeaveHours: boolean;
  notes?: string;
}

export enum TimesheetStatus {
  Draft = 'Draft',
  Submitted = 'Submitted',
  Approved = 'Approved',
  Rejected = 'Rejected'
}

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  employeeName?: string;
  date: string;
  checkInTime?: string;
  checkOutTime?: string;
  status: AttendanceStatus;
  workedHours?: number;
  overtimeHours?: number;
  notes?: string;
}

export enum AttendanceStatus {
  Present = 'Present',
  Remote = 'Remote',
  OnLeave = 'OnLeave',
  Absent = 'Absent',
  Holiday = 'Holiday'
}

export interface PublicHoliday {
  id: string;
  name: string;
  date: string;
  isRecurring: boolean;
  organizationId: string;
}

export interface PayrollAllocationExport {
  employeeCode: string;
  employeeName: string;
  projectCode: string;
  fundCode: string;
  effortPercentage: number;
  monthlySalary: number;
  allocatedAmount: number;
  year: number;
  month: number;
}
