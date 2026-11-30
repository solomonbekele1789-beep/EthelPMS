import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { GovernanceService } from '../../services/governance.service';
import { BoardMemberDto, BoardMemberRole } from '../../models/governance.model';

@Component({
  selector: 'governance-board-member-list',
  standalone: true,
  imports: [CommonModule, DatePipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Board of Directors</h2>
      <button mat-flat-button color="primary" (click)="showForm.set(!showForm())">{{ showForm() ? 'Cancel' : 'Add Board Member' }}</button>
    </div>

    @if (showForm()) {
      <form [formGroup]="form" (ngSubmit)="submit()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Full Name</mat-label><input matInput formControlName="fullName" /></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Role</mat-label>
          <mat-select formControlName="role">
            <mat-option [value]="1">Chairperson</mat-option>
            <mat-option [value]="2">Vice Chairperson</mat-option>
            <mat-option [value]="3">Secretary</mat-option>
            <mat-option [value]="4">Treasurer</mat-option>
            <mat-option [value]="5">Member</mat-option>
            <mat-option [value]="6">Executive Director (Ex-Officio)</mat-option>
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Email</mat-label><input matInput formControlName="email" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Term Start</mat-label><input matInput type="date" formControlName="termStartDate" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="form.invalid">Save</button>
      </form>
    }

    <table mat-table [dataSource]="members()" class="full-width">
      <ng-container matColumnDef="fullName"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let r">{{ r.fullName }}</td></ng-container>
      <ng-container matColumnDef="role"><th mat-header-cell *matHeaderCellDef>Role</th><td mat-cell *matCellDef="let r">{{ roleLabel(r.role) }}</td></ng-container>
      <ng-container matColumnDef="termStartDate"><th mat-header-cell *matHeaderCellDef>Term Start</th><td mat-cell *matCellDef="let r">{{ r.termStartDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="coi"><th mat-header-cell *matHeaderCellDef>COI Declared</th><td mat-cell *matCellDef="let r">{{ r.conflictOfInterestDeclared ? 'Yes' : 'Pending' }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (!r.conflictOfInterestDeclared) {
            <button mat-button color="primary" (click)="declareCoi(r.id)">Record COI</button>
          }
          @if (r.isActive) {
            <button mat-button color="warn" (click)="deactivate(r.id)">Deactivate</button>
          }
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="columns"></tr>
      <tr mat-row *matRowDef="let row; columns: columns;"></tr>
    </table>
  `,
  styles: [`
    .toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
    .inline-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 12px; align-items: center; margin-bottom: 20px; }
    .full-width { width: 100%; }
  `],
})
export default class BoardMemberListComponent implements OnInit {
  private readonly service = inject(GovernanceService);
  private readonly fb = inject(FormBuilder);
  readonly members = signal<BoardMemberDto[]>([]);
  readonly showForm = signal(false);
  readonly columns = ['fullName', 'role', 'termStartDate', 'coi', 'actions'];

  readonly form = this.fb.nonNullable.group({
    fullName: ['', Validators.required],
    role: [5 as BoardMemberRole, Validators.required],
    email: [''],
    termStartDate: [new Date().toISOString().slice(0, 10), Validators.required],
  });

  ngOnInit(): void { this.load(); }
  load(): void { this.service.listBoardMembers().subscribe({ next: (r) => this.members.set(r) }); }

  roleLabel(role: BoardMemberRole): string {
    return ({ 1: 'Chairperson', 2: 'Vice Chair', 3: 'Secretary', 4: 'Treasurer', 5: 'Member', 6: 'ED (Ex-Officio)' } as Record<number, string>)[role] ?? 'Member';
  }

  submit(): void {
    if (this.form.invalid) return;
    const v = this.form.getRawValue();
    this.service.createBoardMember({ ...v, termStartDate: new Date(v.termStartDate).toISOString() }).subscribe({
      next: () => { this.showForm.set(false); this.load(); },
    });
  }

  declareCoi(id: string): void { this.service.declareCoi(id).subscribe({ next: () => this.load() }); }
  deactivate(id: string): void { this.service.deactivateBoardMember(id).subscribe({ next: () => this.load() }); }
}
