import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { GovernanceService } from '../../services/governance.service';
import { BoardResolutionDto, GovernanceMeetingDto, MeetingType, ResolutionStatus } from '../../models/governance.model';

@Component({
  selector: 'governance-meeting-resolution-list',
  standalone: true,
  imports: [CommonModule, DatePipe, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Meetings &amp; General Assemblies</h2>
      <button mat-flat-button color="primary" (click)="showMeetingForm.set(!showMeetingForm())">{{ showMeetingForm() ? 'Cancel' : 'Schedule Meeting' }}</button>
    </div>

    @if (showMeetingForm()) {
      <form [formGroup]="meetingForm" (ngSubmit)="submitMeeting()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Title</mat-label><input matInput formControlName="title" /></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Type</mat-label>
          <mat-select formControlName="meetingType">
            <mat-option [value]="1">Board Meeting</mat-option>
            <mat-option [value]="2">Annual General Assembly</mat-option>
            <mat-option [value]="3">Extraordinary GA</mat-option>
            <mat-option [value]="4">Committee Meeting</mat-option>
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Date</mat-label><input matInput type="date" formControlName="meetingDate" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Quorum Required</mat-label><input matInput type="number" formControlName="quorumRequired" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="meetingForm.invalid">Schedule</button>
      </form>
    }

    <table mat-table [dataSource]="meetings()" class="full-width" style="margin-bottom: 32px;">
      <ng-container matColumnDef="title"><th mat-header-cell *matHeaderCellDef>Meeting</th><td mat-cell *matCellDef="let r">{{ r.title }}</td></ng-container>
      <ng-container matColumnDef="meetingDate"><th mat-header-cell *matHeaderCellDef>Date</th><td mat-cell *matCellDef="let r">{{ r.meetingDate | date: 'mediumDate' }}</td></ng-container>
      <ng-container matColumnDef="quorum"><th mat-header-cell *matHeaderCellDef>Quorum</th><td mat-cell *matCellDef="let r">{{ r.attendeesCount }} / {{ r.quorumRequired }}</td></ng-container>
      <tr mat-header-row *matHeaderRowDef="meetingCols"></tr>
      <tr mat-row *matRowDef="let row; columns: meetingCols;"></tr>
    </table>

    <div class="toolbar">
      <h2>Board Resolutions</h2>
      <button mat-flat-button color="primary" (click)="showResForm.set(!showResForm())">{{ showResForm() ? 'Cancel' : 'New Resolution' }}</button>
    </div>

    @if (showResForm()) {
      <form [formGroup]="resForm" (ngSubmit)="submitResolution()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Resolution #</mat-label><input matInput formControlName="resolutionNumber" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Title</mat-label><input matInput formControlName="title" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Description</mat-label><input matInput formControlName="description" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="resForm.invalid">Create</button>
      </form>
    }

    <table mat-table [dataSource]="resolutions()" class="full-width">
      <ng-container matColumnDef="resolutionNumber"><th mat-header-cell *matHeaderCellDef>#</th><td mat-cell *matCellDef="let r">{{ r.resolutionNumber }}</td></ng-container>
      <ng-container matColumnDef="title"><th mat-header-cell *matHeaderCellDef>Resolution</th><td mat-cell *matCellDef="let r">{{ r.title }}</td></ng-container>
      <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ resStatusLabel(r.status) }}</td></ng-container>
      <ng-container matColumnDef="actions">
        <th mat-header-cell *matHeaderCellDef>Actions</th>
        <td mat-cell *matCellDef="let r">
          @if (r.status === 1) {
            <button mat-button color="primary" (click)="passResolution(r.id)">Mark Passed</button>
          }
          @if (r.status === 2) {
            <button mat-button color="accent" (click)="implementResolution(r.id)">Mark Implemented</button>
          }
        </td>
      </ng-container>
      <tr mat-header-row *matHeaderRowDef="resCols"></tr>
      <tr mat-row *matRowDef="let row; columns: resCols;"></tr>
    </table>
  `,
  styles: [`
    .toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; }
    .inline-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(180px, 1fr)); gap: 12px; align-items: center; margin-bottom: 16px; }
    .full-width { width: 100%; }
  `],
})
export default class MeetingResolutionListComponent implements OnInit {
  private readonly service = inject(GovernanceService);
  private readonly fb = inject(FormBuilder);

  readonly meetings = signal<GovernanceMeetingDto[]>([]);
  readonly resolutions = signal<BoardResolutionDto[]>([]);
  readonly showMeetingForm = signal(false);
  readonly showResForm = signal(false);
  readonly meetingCols = ['title', 'meetingDate', 'quorum'];
  readonly resCols = ['resolutionNumber', 'title', 'status', 'actions'];

  readonly meetingForm = this.fb.nonNullable.group({
    title: ['', Validators.required],
    meetingType: [1 as MeetingType, Validators.required],
    meetingDate: [new Date().toISOString().slice(0, 10), Validators.required],
    quorumRequired: [3, [Validators.required, Validators.min(1)]],
  });

  readonly resForm = this.fb.nonNullable.group({
    resolutionNumber: ['', Validators.required],
    title: ['', Validators.required],
    description: ['', Validators.required],
  });

  ngOnInit(): void { this.load(); }
  load(): void {
    this.service.listMeetings().subscribe({ next: (m) => this.meetings.set(m) });
    this.service.listResolutions().subscribe({ next: (r) => this.resolutions.set(r) });
  }

  resStatusLabel(s: ResolutionStatus): string {
    return ({ 1: 'Proposed', 2: 'Passed', 3: 'Rejected', 4: 'Deferred', 5: 'Implemented' } as Record<number, string>)[s] ?? 'Unknown';
  }

  submitMeeting(): void {
    if (this.meetingForm.invalid) return;
    const v = this.meetingForm.getRawValue();
    this.service.scheduleMeeting({ ...v, meetingDate: new Date(v.meetingDate).toISOString() }).subscribe({
      next: () => { this.showMeetingForm.set(false); this.load(); },
    });
  }

  submitResolution(): void {
    if (this.resForm.invalid) return;
    this.service.createResolution(this.resForm.getRawValue()).subscribe({
      next: () => { this.showResForm.set(false); this.load(); },
    });
  }

  passResolution(id: string): void { this.service.recordVote(id, 1, 0, 0).subscribe({ next: () => this.load() }); }
  implementResolution(id: string): void { this.service.markResolutionImplemented(id).subscribe({ next: () => this.load() }); }
}
