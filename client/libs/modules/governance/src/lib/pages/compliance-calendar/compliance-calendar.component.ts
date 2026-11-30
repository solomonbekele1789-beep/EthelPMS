import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { GovernanceService } from '../../services/governance.service';
import { ComplianceFilingDto, ComplianceFilingType, ComplianceStatus } from '../../models/governance.model';

@Component({
  selector: 'governance-compliance-calendar',
  standalone: true,
  imports: [CommonModule, DatePipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>ACSO &amp; Statutory Compliance Calendar</h2>
      <button mat-flat-button color="primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Cancel' : 'Add Filing Deadline' }}</button>
    </div>

    @if (showForm()) {
      <form [formGroup]="form" (ngSubmit)="submit()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Title</mat-label><input matInput formControlName="title" /></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Filing Type</mat-label>
          <mat-select formControlName="filingType">
            <mat-option [value]="1">ACSO Annual Activity Report</mat-option>
            <mat-option [value]="2">ACSO Annual Financial Report</mat-option>
            <mat-option [value]="3">ACSO License Renewal</mat-option>
            <mat-option [value]="4">Tax Clearance</mat-option>
            <mat-option [value]="5">External Audit Report</mat-option>
            <mat-option [value]="6">Donor Compliance Filing</mat-option>
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Regulator</mat-label><input matInput formControlName="regulatoryBody" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Fiscal Year</mat-label><input matInput type="number" formControlName="fiscalYear" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Due Date</mat-label><input matInput type="date" formControlName="dueDate" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Save</button>
      </form>
    }

    <table mat-table [dataSource]="filings()" class="full-width">
      <ng-container matColumnDef="title"><th mat-header-cell *matHeaderCellDef>Filing</th><td mat-cell *matCellDef="let r">{{ r.title }}</td></ng-container>
      <ng-container matColumnDef="regulatoryBody"><th mat-header-cell *matHeaderCellDef>Regulator</th><td mat-cell *matCellDef="let r">{{ r.regulatoryBody }}</td></ng-container>
      <ng-container matColumnDef="fiscalYear"><th mat-header-cell *matHeaderCellDef>FY</th><td mat-cell *matCellDef="let r">{{ r.fiscalYear }}</td></ng-container>
      <ng-container matColumnDef="dueDate"><th mat-header-cell *matHeaderCellDef>Due Date</th><td mat-cell *matCellDef="let r">{{ r.dueDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ statusLabel(r.status) }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (r.status === 1 || r.status === 2 || r.status === 5) {
            <button mat-button color="primary" (click)="markSubmitted(r.id)">Mark Submitted</button>
          }
          @if (r.status === 3) {
            <button mat-button color="accent" (click)="markApproved(r.id)">Mark Approved</button>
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
export default class ComplianceCalendarComponent implements OnInit {
  private readonly service = inject(GovernanceService);
  private readonly fb = inject(FormBuilder);
  readonly filings = signal<ComplianceFilingDto[]>([]);
  readonly showForm = signal(false);
  readonly columns = ['title', 'regulatoryBody', 'fiscalYear', 'dueDate', 'status', 'actions'];

  readonly form = this.fb.nonNullable.group({
    title: ['', Validators.required],
    filingType: [1 as ComplianceFilingType, Validators.required],
    regulatoryBody: ['ACSO', Validators.required],
    fiscalYear: [new Date().getFullYear(), Validators.required],
    dueDate: [new Date().toISOString().slice(0, 10), Validators.required],
  });

  ngOnInit(): void { this.load(); }
  load(): void { this.service.listComplianceFilings().subscribe({ next: (f) => this.filings.set(f) }); }

  statusLabel(s: ComplianceStatus): string {
    return ({ 1: 'Upcoming', 2: 'In Progress', 3: 'Submitted', 4: 'Approved', 5: 'Overdue' } as Record<number, string>)[s] ?? 'Upcoming';
  }

  submit(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.service.createComplianceFiling({ ...v, dueDate: new Date(v.dueDate).toISOString() }).subscribe({
      next: () => { this.showForm.set(false); this.load(); },
    });
  }

  markSubmitted(id: string): void { this.service.submitComplianceFiling(id).subscribe({ next: () => this.load() }); }
  markApproved(id: string): void { this.service.approveComplianceFiling(id).subscribe({ next: () => this.load() }); }
}
