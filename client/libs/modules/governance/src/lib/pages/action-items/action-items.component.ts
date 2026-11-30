import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { TranslatePipe } from '@ngx-translate/core';
import { GovernanceService } from '../../services/governance.service';
import { GovernanceMeetingDto, ActionItemDto } from '../../models/governance.model';

@Component({
  selector: 'governance-action-items',
  standalone: true,
  imports: [
    CommonModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    MatProgressBarModule,
    TranslatePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="action-items-container">
      <div class="toolbar">
        <mat-form-field appearance="outline" class="meeting-filter">
          <mat-label>Select Meeting</mat-label>
          <mat-select [(value)]="selectedMeetingId" (selectionChange)="onMeetingChange()">
            <mat-option value="">— All Open Meetings —</mat-option>
            @for (m of meetings(); track m.id) {
              <mat-option [value]="m.id">{{ m.title }} ({{ m.meetingDate | date:'mediumDate' }})</mat-option>
            }
          </mat-select>
        </mat-form-field>
      </div>

      @if (loading()) {
        <mat-progress-bar mode="indeterminate"></mat-progress-bar>
      }

      <!-- Summary chips -->
      @if (!loading() && actionItems().length > 0) {
        <div class="summary-chips">
          <mat-chip [style.background-color]="'#f44336'" [style.color]="'white'">
            {{ overdueCount() }} Overdue
          </mat-chip>
          <mat-chip [style.background-color]="'#ff9800'" [style.color]="'white'">
            {{ openCount() }} Open
          </mat-chip>
          <mat-chip [style.background-color]="'#4caf50'" [style.color]="'white'">
            {{ completedCount() }} Completed
          </mat-chip>
        </div>
      }

      @if (!loading() && actionItems().length === 0) {
        <div class="empty-state">
          <mat-icon>task_alt</mat-icon>
          <p>No action items found. Select a meeting to view its action items.</p>
        </div>
      } @else if (!loading()) {
        <table mat-table [dataSource]="actionItems()">
          <ng-container matColumnDef="meeting">
            <th mat-header-cell *matHeaderCellDef>Meeting</th>
            <td mat-cell *matCellDef="let a">{{ a.meetingTitle || a.governanceMeetingId }}</td>
          </ng-container>

          <ng-container matColumnDef="title">
            <th mat-header-cell *matHeaderCellDef>Action Item</th>
            <td mat-cell *matCellDef="let a">
              <strong>{{ a.title }}</strong>
              @if (a.description) {
                <div class="description">{{ a.description }}</div>
              }
            </td>
          </ng-container>

          <ng-container matColumnDef="dueDate">
            <th mat-header-cell *matHeaderCellDef>Due Date</th>
            <td mat-cell *matCellDef="let a">
              @if (a.dueDate) {
                <span [class.overdue]="a.isOverdue && !a.isCompleted">
                  {{ a.dueDate | date:'mediumDate' }}
                </span>
              } @else {
                <span>—</span>
              }
            </td>
          </ng-container>

          <ng-container matColumnDef="status">
            <th mat-header-cell *matHeaderCellDef>Status</th>
            <td mat-cell *matCellDef="let a">
              @if (a.isCompleted) {
                <mat-chip style="background-color:#4caf50;color:white;">Completed</mat-chip>
              } @else if (a.isOverdue) {
                <mat-chip style="background-color:#f44336;color:white;">Overdue</mat-chip>
              } @else {
                <mat-chip style="background-color:#ff9800;color:white;">Open</mat-chip>
              }
            </td>
          </ng-container>

          <ng-container matColumnDef="completedAt">
            <th mat-header-cell *matHeaderCellDef>Completed</th>
            <td mat-cell *matCellDef="let a">
              {{ a.completedAt ? (a.completedAt | date:'mediumDate') : '—' }}
            </td>
          </ng-container>

          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef></th>
            <td mat-cell *matCellDef="let a">
              @if (!a.isCompleted) {
                <button mat-icon-button color="primary"
                        (click)="complete(a)"
                        title="Mark Complete">
                  <mat-icon>check_circle</mat-icon>
                </button>
              }
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
          <tr mat-row *matRowDef="let row; columns: displayedColumns;"
              [class.completed-row]="row.isCompleted"></tr>
        </table>
      }
    </div>
  `,
  styles: [`
    .action-items-container { padding: 16px 0; }
    .toolbar { margin-bottom: 16px; }
    .meeting-filter { width: 400px; max-width: 100%; }
    .summary-chips { display: flex; gap: 8px; margin-bottom: 16px; flex-wrap: wrap; }
    .empty-state {
      text-align: center; padding: 48px; color: rgba(0,0,0,.6);
      mat-icon { font-size: 64px; width: 64px; height: 64px; margin-bottom: 16px; }
    }
    table { width: 100%; }
    .description { font-size: 12px; color: rgba(0,0,0,.54); margin-top: 2px; }
    .overdue { color: #c62828; font-weight: 600; }
    .completed-row { opacity: 0.65; text-decoration: line-through; }
  `],
})
export default class ActionItemsComponent implements OnInit {
  meetings = signal<GovernanceMeetingDto[]>([]);
  actionItems = signal<ActionItemDto[]>([]);
  loading = signal(false);
  selectedMeetingId = '';

  displayedColumns = ['meeting', 'title', 'dueDate', 'status', 'completedAt', 'actions'];

  overdueCount = () => this.actionItems().filter(a => a.isOverdue && !a.isCompleted).length;
  openCount = () => this.actionItems().filter(a => !a.isCompleted && !a.isOverdue).length;
  completedCount = () => this.actionItems().filter(a => a.isCompleted).length;

  constructor(private govService: GovernanceService) {}

  ngOnInit() {
    this.loadMeetings();
  }

  loadMeetings() {
    this.govService.listMeetings().subscribe({
      next: (data) => this.meetings.set(data),
    });
  }

  onMeetingChange() {
    if (this.selectedMeetingId) {
      this.loadActionItemsForMeeting(this.selectedMeetingId);
    } else {
      this.actionItems.set([]);
    }
  }

  loadActionItemsForMeeting(meetingId: string) {
    this.loading.set(true);
    this.govService.listActionItems(meetingId).subscribe({
      next: (data) => { this.actionItems.set(data); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  complete(item: ActionItemDto) {
    this.govService.completeActionItem(item.governanceMeetingId, item.id).subscribe({
      next: () => this.loadActionItemsForMeeting(item.governanceMeetingId),
    });
  }
}
