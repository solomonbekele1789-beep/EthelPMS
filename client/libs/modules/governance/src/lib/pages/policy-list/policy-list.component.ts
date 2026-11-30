import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { GovernanceService } from '../../services/governance.service';
import { OrganizationalPolicyDto, PolicyStatus } from '../../models/governance.model';

@Component({
  selector: 'governance-policy-list',
  standalone: true,
  imports: [CommonModule, DatePipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Organizational Policies</h2>
      <button mat-flat-button color="primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Cancel' : 'Add Policy' }}</button>
    </div>

    @if (showForm()) {
      <form [formGroup]="form" (ngSubmit)="submit()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Code</mat-label><input matInput formControlName="policyCode" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Title</mat-label><input matInput formControlName="title" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Category</mat-label><input matInput formControlName="category" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Version</mat-label><input matInput formControlName="version" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Effective Date</mat-label><input matInput type="date" formControlName="effectiveDate" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Save</button>
      </form>
    }

    <table mat-table [dataSource]="policies()" class="full-width">
      <ng-container matColumnDef="policyCode"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.policyCode }}</td></ng-container>
      <ng-container matColumnDef="title"><th mat-header-cell *matHeaderCellDef>Title</th><td mat-cell *matCellDef="let r">{{ r.title }}</td></ng-container>
      <ng-container matColumnDef="category"><th mat-header-cell *matHeaderCellDef>Category</th><td mat-cell *matCellDef="let r">{{ r.category }}</td></ng-container>
      <ng-container matColumnDef="version"><th mat-header-cell *matHeaderCellDef>Version</th><td mat-cell *matCellDef="let r">{{ r.version }}</td></ng-container>
      <ng-container matColumnDef="effectiveDate"><th mat-header-cell *matHeaderCellDef>Effective</th><td mat-cell *matCellDef="let r">{{ r.effectiveDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ statusLabel(r.status) }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (r.status === 1) {
            <button mat-button color="primary" (click)="approve(r.id)">Approve</button>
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
export default class PolicyListComponent implements OnInit {
  private readonly service = inject(GovernanceService);
  private readonly fb = inject(FormBuilder);
  readonly policies = signal<OrganizationalPolicyDto[]>([]);
  readonly showForm = signal(false);
  readonly columns = ['policyCode', 'title', 'category', 'version', 'effectiveDate', 'status', 'actions'];

  readonly form = this.fb.nonNullable.group({
    policyCode: ['', Validators.required],
    title: ['', Validators.required],
    category: ['Governance', Validators.required],
    version: ['1.0', Validators.required],
    effectiveDate: [new Date().toISOString().slice(0, 10), Validators.required],
  });

  ngOnInit(): void { this.load(); }
  load(): void { this.service.listPolicies().subscribe({ next: (p) => this.policies.set(p) }); }

  statusLabel(s: PolicyStatus): string {
    return ({ 1: 'Draft', 2: 'Active', 3: 'Under Review', 4: 'Archived' } as Record<number, string>)[s] ?? 'Draft';
  }

  submit(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.service.createPolicy({ ...v, effectiveDate: new Date(v.effectiveDate).toISOString() }).subscribe({
      next: () => { this.showForm.set(false); this.load(); },
    });
  }

  approve(id: string): void { this.service.approvePolicy(id).subscribe({ next: () => this.load() }); }
}
