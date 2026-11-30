import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { HrService } from '../../services/hr.service';
import { DepartmentDto, EmployeeDto, EmploymentStatus, EmploymentType, PositionDto } from '../../models/hr.model';

@Component({
  selector: 'hr-employee-list',
  standalone: true,
  imports: [CommonModule, DatePipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Employee Directory</h2>
      <button mat-flat-button color="primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Cancel' : 'Add Employee' }}</button>
    </div>

    @if (showForm()) {
      <form [formGroup]="form" (ngSubmit)="submit()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Emp #</mat-label><input matInput formControlName="employeeNumber" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>First Name</mat-label><input matInput formControlName="firstName" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Last Name</mat-label><input matInput formControlName="lastName" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Email</mat-label><input matInput formControlName="email" /></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Department</mat-label>
          <mat-select formControlName="departmentId">
            @for (d of departments(); track d.id) { <mat-option [value]="d.id">{{ d.name }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Position</mat-label>
          <mat-select formControlName="positionId">
            @for (p of positions(); track p.id) { <mat-option [value]="p.id">{{ p.title }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Hire Date</mat-label><input matInput type="date" formControlName="hireDate" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Save</button>
      </form>
    }

    <table mat-table [dataSource]="employees()" class="full-width">
      <ng-container matColumnDef="employeeNumber"><th mat-header-cell *matHeaderCellDef>Emp #</th><td mat-cell *matCellDef="let r">{{ r.employeeNumber }}</td></ng-container>
      <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let r">{{ r.firstName }} {{ r.lastName }}</td></ng-container>
      <ng-container matColumnDef="departmentName"><th mat-header-cell *matHeaderCellDef>Department</th><td mat-cell *matCellDef="let r">{{ r.departmentName }}</td></ng-container>
      <ng-container matColumnDef="positionTitle"><th mat-header-cell *matHeaderCellDef>Position</th><td mat-cell *matCellDef="let r">{{ r.positionTitle }}</td></ng-container>
      <ng-container matColumnDef="hireDate"><th mat-header-cell *matHeaderCellDef>Hire Date</th><td mat-cell *matCellDef="let r">{{ r.hireDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ statusLabel(r.status) }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (r.status === 1) {
            <button mat-button color="warn" (click)="terminate(r.id)">Terminate</button>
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
export default class EmployeeListComponent implements OnInit {
  private readonly service = inject(HrService);
  private readonly fb = inject(FormBuilder);

  readonly employees = signal<EmployeeDto[]>([]);
  readonly departments = signal<DepartmentDto[]>([]);
  readonly positions = signal<PositionDto[]>([]);
  readonly showForm = signal(false);
  readonly columns = ['employeeNumber', 'name', 'departmentName', 'positionTitle', 'hireDate', 'status', 'actions'];

  readonly form = this.fb.nonNullable.group({
    employeeNumber: ['', Validators.required],
    firstName: ['', Validators.required],
    lastName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    departmentId: ['', Validators.required],
    positionId: ['', Validators.required],
    employmentType: [1 as EmploymentType, Validators.required],
    hireDate: [new Date().toISOString().slice(0, 10), Validators.required],
  });

  ngOnInit(): void {
    this.service.listDepartments().subscribe({ next: (d) => this.departments.set(d) });
    this.service.listPositions().subscribe({ next: (p) => this.positions.set(p) });
    this.load();
  }

  load(): void { this.service.listEmployees().subscribe({ next: (e) => this.employees.set(e) }); }

  statusLabel(s: EmploymentStatus): string {
    return ({ 1: 'Active', 2: 'Probation', 3: 'On Leave', 4: 'Suspended', 5: 'Terminated', 6: 'Resigned' } as Record<number, string>)[s] ?? 'Active';
  }

  submit(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.service.createEmployee({ ...v, hireDate: new Date(v.hireDate).toISOString() }).subscribe({
      next: () => { this.showForm.set(false); this.load(); },
    });
  }

  terminate(id: string): void { this.service.terminateEmployee(id).subscribe({ next: () => this.load() }); }
}
