import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { HrService } from '../../services/hr.service';
import { EmployeeDto, LeaveRequestDto, LeaveRequestStatus, LeaveType } from '../../models/hr.model';

@Component({
  selector: 'hr-leave-request-list',
  standalone: true,
  imports: [CommonModule, DatePipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Leave Requests</h2>
      <button mat-flat-button color="primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Cancel' : 'Submit Leave' }}</button>
    </div>

    @if (showForm()) {
      <form [formGroup]="form" (ngSubmit)="submit()" class="inline-form">
        <mat-form-field appearance="outline">
          <mat-label>Employee</mat-label>
          <mat-select formControlName="employeeId">
            @for (e of employees(); track e.id) { <mat-option [value]="e.id">{{ e.firstName }} {{ e.lastName }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Leave Type</mat-label>
          <mat-select formControlName="leaveType">
            <mat-option [value]="1">Annual</mat-option>
            <mat-option [value]="2">Sick</mat-option>
            <mat-option [value]="3">Maternity</mat-option>
            <mat-option [value]="4">Paternity</mat-option>
            <mat-option [value]="5">Compassionate</mat-option>
            <mat-option [value]="6">Unpaid</mat-option>
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Start</mat-label><input matInput type="date" formControlName="startDate" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>End</mat-label><input matInput type="date" formControlName="endDate" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Reason</mat-label><input matInput formControlName="reason" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Submit</button>
      </form>
    }

    <table mat-table [dataSource]="requests()" class="full-width">
      <ng-container matColumnDef="employeeName"><th mat-header-cell *matHeaderCellDef>Employee</th><td mat-cell *matCellDef="let r">{{ r.employeeName }}</td></ng-container>
      <ng-container matColumnDef="startDate"><th mat-header-cell *matHeaderCellDef>From</th><td mat-cell *matCellDef="let r">{{ r.startDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="endDate"><th mat-header-cell *matHeaderCellDef>To</th><td mat-cell *matCellDef="let r">{{ r.endDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="totalDays"><th mat-header-cell *matHeaderCellDef>Days</th><td mat-cell *matCellDef="let r">{{ r.totalDays }}</td></ng-container>
      <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ statusLabel(r.status) }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (r.status === 1) {
            <button mat-button color="primary" (click)="approve(r.id)">Approve</button>
            <button mat-button color="warn" (click)="reject(r.id)">Reject</button>
          }
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns;"></tr>
    </table>
  `,
  styles: [`
    .toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
    .inline-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 12px; align-items: center; margin-bottom: 20px; }
    .full-width { width: 100%; }
  `],
})
export default class LeaveRequestListComponent implements OnInit {
  private readonly service = inject(HrService);
  private readonly fb = inject(FormBuilder);

  readonly employees = signal<EmployeeDto[]>([]);
  readonly requests = signal<LeaveRequestDto[]>([]);
  readonly showForm = signal(false);
  readonly columns = ['employeeName', 'startDate', 'endDate', 'totalDays', 'status', 'actions'];

  readonly form = this.fb.nonNullable.group({
    employeeId: ['', Validators.required],
    leaveType: [1 as LeaveType, Validators.required],
    startDate: [new Date().toISOString().slice(0, 10), Validators.required],
    endDate: [new Date().toISOString().slice(0, 10), Validators.required],
    reason: [''],
  });

  ngOnInit(): void {
    this.service.listEmployees().subscribe({ next: (e) => this.employees.set(e) });
    this.load();
  }

  load(): void { this.service.listLeaveRequests().subscribe({ next: (r) => this.requests.set(r) }); }

  statusLabel(s: LeaveRequestStatus): string {
    return ({ 1: 'Pending', 2: 'Approved', 3: 'Rejected', 4: 'Cancelled' } as Record<number, string>)[s] ?? 'Pending';
  }

  submit(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.service.submitLeaveRequest({
      ...v,
      startDate: new Date(v.startDate).toISOString(),
      endDate: new Date(v.endDate).toISOString(),
    }).subscribe({ next: () => { this.showForm.set(false); this.load(); } });
  }

  approve(id: string): void { this.service.approveLeave(id).subscribe({ next: () => this.load() }); }
  reject(id: string): void { this.service.rejectLeave(id).subscribe({ next: () => this.load() }); }
}
