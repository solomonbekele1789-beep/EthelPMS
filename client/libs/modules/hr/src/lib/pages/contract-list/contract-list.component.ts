import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { HrService } from '../../services/hr.service';
import { ContractStatus, EmployeeDto, EmploymentContractDto } from '../../models/hr.model';

@Component({
  selector: 'hr-contract-list',
  standalone: true,
  imports: [CommonModule, DatePipe, DecimalPipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Employment Contracts</h2>
      <button mat-flat-button color="primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Cancel' : 'New Contract' }}</button>
    </div>

    @if (showForm()) {
      <form [formGroup]="form" (ngSubmit)="submit()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Contract #</mat-label><input matInput formControlName="contractNumber" /></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Employee</mat-label>
          <mat-select formControlName="employeeId">
            @for (e of employees(); track e.id) { <mat-option [value]="e.id">{{ e.employeeNumber }} — {{ e.firstName }} {{ e.lastName }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Start Date</mat-label><input matInput type="date" formControlName="startDate" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Gross Salary</mat-label><input matInput type="number" formControlName="grossSalary" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>FTE %</mat-label><input matInput type="number" formControlName="ftePercentage" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Create</button>
      </form>
    }

    <table mat-table [dataSource]="contracts()" class="full-width">
      <ng-container matColumnDef="contractNumber"><th mat-header-cell *matHeaderCellDef>Contract #</th><td mat-cell *matCellDef="let r">{{ r.contractNumber }}</td></ng-container>
      <ng-container matColumnDef="employeeName"><th mat-header-cell *matHeaderCellDef>Employee</th><td mat-cell *matCellDef="let r">{{ r.employeeName }}</td></ng-container>
      <ng-container matColumnDef="startDate"><th mat-header-cell *matHeaderCellDef>Start</th><td mat-cell *matCellDef="let r">{{ r.startDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="grossSalary"><th mat-header-cell *matHeaderCellDef>Gross Salary</th><td mat-cell *matCellDef="let r">{{ r.grossSalary | number: '1.2-2' }} {{ r.currencyCode }}</td></ng-container>
      <ng-container matColumnDef="ftePercentage"><th mat-header-cell *matHeaderCellDef>FTE</th><td mat-cell *matCellDef="let r">{{ r.ftePercentage }}%</td></ng-container>
      <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ statusLabel(r.status) }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (r.status === 1) {
            <button mat-button color="primary" (click)="activate(r.id)">Activate</button>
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
export default class ContractListComponent implements OnInit {
  private readonly service = inject(HrService);
  private readonly fb = inject(FormBuilder);

  readonly employees = signal<EmployeeDto[]>([]);
  readonly contracts = signal<EmploymentContractDto[]>([]);
  readonly showForm = signal(false);
  readonly columns = ['contractNumber', 'employeeName', 'startDate', 'grossSalary', 'ftePercentage', 'status', 'actions'];

  readonly form = this.fb.nonNullable.group({
    contractNumber: ['', Validators.required],
    employeeId: ['', Validators.required],
    startDate: [new Date().toISOString().slice(0, 10), Validators.required],
    grossSalary: [0, [Validators.required, Validators.min(1)]],
    currencyCode: ['ETB', Validators.required],
    ftePercentage: [100, [Validators.required, Validators.min(1), Validators.max(100)]],
  });

  ngOnInit(): void {
    this.service.listEmployees().subscribe({ next: (e) => this.employees.set(e) });
    this.load();
  }

  load(): void { this.service.listContracts().subscribe({ next: (c) => this.contracts.set(c) }); }

  statusLabel(s: ContractStatus): string {
    return ({ 1: 'Draft', 2: 'Active', 3: 'Expired', 4: 'Renewed', 5: 'Terminated' } as Record<number, string>)[s] ?? 'Draft';
  }

  submit(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.service.createContract({ ...v, startDate: new Date(v.startDate).toISOString() }).subscribe({
      next: () => { this.showForm.set(false); this.load(); },
    });
  }

  activate(id: string): void { this.service.activateContract(id).subscribe({ next: () => this.load() }); }
}
