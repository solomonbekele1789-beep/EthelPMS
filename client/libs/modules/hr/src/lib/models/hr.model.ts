export type EmploymentType = 1 | 2 | 3 | 4 | 5 | 6;
export type EmploymentStatus = 1 | 2 | 3 | 4 | 5 | 6;
export type ContractStatus = 1 | 2 | 3 | 4 | 5;
export type LeaveType = 1 | 2 | 3 | 4 | 5 | 6 | 7;
export type LeaveRequestStatus = 1 | 2 | 3 | 4;

export interface DepartmentDto {
  id: string;
  code: string;
  name: string;
  parentDepartmentId?: string;
  officeId?: string;
  headEmployeeId?: string;
  description?: string;
  isActive: boolean;
}

export interface PositionDto {
  id: string;
  code: string;
  title: string;
  departmentId: string;
  departmentName: string;
  gradeLevel?: string;
  minSalary?: number;
  maxSalary?: number;
  currencyCode: string;
  isActive: boolean;
}

export interface EmployeeDto {
  id: string;
  employeeNumber: string;
  firstName: string;
  lastName: string;
  email: string;
  phone?: string;
  departmentId: string;
  departmentName: string;
  positionId: string;
  positionTitle: string;
  employmentType: EmploymentType;
  status: EmploymentStatus;
  hireDate: string;
  terminationDate?: string;
}

export interface EmploymentContractDto {
  id: string;
  contractNumber: string;
  employeeId: string;
  employeeName: string;
  projectId?: string;
  fundCodeId?: string;
  startDate: string;
  endDate?: string;
  grossSalary: number;
  currencyCode: string;
  ftePercentage: number;
  status: ContractStatus;
}

export interface LeaveRequestDto {
  id: string;
  employeeId: string;
  employeeName: string;
  leaveType: LeaveType;
  startDate: string;
  endDate: string;
  totalDays: number;
  reason?: string;
  status: LeaveRequestStatus;
}

export interface HrSummaryDto {
  activeEmployees: number;
  activeDepartments: number;
  activeContracts: number;
  contractsExpiringIn30Days: number;
  pendingLeaveRequests: number;
}
