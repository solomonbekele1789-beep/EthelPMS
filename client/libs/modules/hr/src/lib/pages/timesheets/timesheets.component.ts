import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { TimesheetService } from '../../services/timesheet.service';
import { Timesheet, TimesheetStatus } from '../../models/timesheet.model';

@Component({
  selector: 'ethelpms-timesheets',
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
    TranslatePipe,
  ],
  template: `
    <div class="timesheets-container">
      <div class="header">
        <h2>{{ 'hr.timesheets.title' | translate }}</h2>
        <button mat-raised-button color="primary" (click)="createTimesheet()">
          <mat-icon>add</mat-icon>
          {{ 'hr.timesheets.new' | translate }}
        </button>
      </div>

      <mat-card>
        <mat-card-content>
          <div class="filters">
            <mat-form-field appearance="outline">
              <mat-label>{{ 'common.status' | translate }}</mat-label>
              <mat-select [(value)]="selectedStatus" (selectionChange)="loadTimesheets()">
                <mat-option value="">{{ 'common.all' | translate }}</mat-option>
                <mat-option value="Draft">Draft</mat-option>
                <mat-option value="Submitted">Submitted</mat-option>
                <mat-option value="Approved">Approved</mat-option>
                <mat-option value="Rejected">Rejected</mat-option>
              </mat-select>
            </mat-form-field>
          </div>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (timesheets().length === 0) {
            <div class="empty-state">
              <mat-icon>description</mat-icon>
              <p>{{ 'hr.timesheets.noData' | translate }}</p>
            </div>
          } @else {
            <table mat-table [dataSource]="timesheets()">
              <ng-container matColumnDef="weekPeriod">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.timesheets.weekPeriod' | translate }}</th>
                <td mat-cell *matCellDef="let timesheet">
                  {{ timesheet.weekStartDate | date:'shortDate' }} - {{ timesheet.weekEndDate | date:'shortDate' }}
                </td>
              </ng-container>

              <ng-container matColumnDef="employeeName">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.timesheets.employee' | translate }}</th>
                <td mat-cell *matCellDef="let timesheet">{{ timesheet.employeeName }}</td>
              </ng-container>

              <ng-container matColumnDef="totalHours">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.timesheets.totalHours' | translate }}</th>
                <td mat-cell *matCellDef="let timesheet">{{ timesheet.totalHoursWorked }} hrs</td>
              </ng-container>

              <ng-container matColumnDef="status">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.status' | translate }}</th>
                <td mat-cell *matCellDef="let timesheet">
                  <mat-chip [style.background-color]="getStatusColor(timesheet.status)">
                    {{ timesheet.status }}
                  </mat-chip>
                </td>
              </ng-container>

              <ng-container matColumnDef="actions">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.actions' | translate }}</th>
                <td mat-cell *matCellDef="let timesheet">
                  <button mat-icon-button (click)="viewTimesheet(timesheet)">
                    <mat-icon>visibility</mat-icon>
                  </button>
                  @if (timesheet.status === 'Draft') {
                    <button mat-icon-button (click)="submitTimesheet(timesheet.id)">
                      <mat-icon>send</mat-icon>
                    </button>
                  }
                  @if (timesheet.status === 'Submitted') {
                    <button mat-icon-button color="primary" (click)="approveTimesheet(timesheet.id)">
                      <mat-icon>check_circle</mat-icon>
                    </button>
                  }
                </td>
              </ng-container>

              <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
              <tr mat-row *matRowDef="let row; columns: displayedColumns;"></tr>
            </table>
          }
        </mat-card-content>
      </mat-card>
    </div>
  `,
  styles: [`
    .timesheets-container {
      padding: 24px;
    }

    .header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 24px;

      h2 {
        margin: 0;
        font-size: 24px;
        font-weight: 500;
      }
    }

    .filters {
      display: flex;
      gap: 16px;
      margin-bottom: 24px;

      mat-form-field {
        width: 200px;
      }
    }

    .loading, .empty-state {
      text-align: center;
      padding: 48px;
      color: rgba(0, 0, 0, 0.6);

      mat-icon {
        font-size: 64px;
        width: 64px;
        height: 64px;
        margin-bottom: 16px;
      }
    }

    table {
      width: 100%;
    }

    mat-chip {
      color: white;
      font-weight: 500;
    }
  `],
})
export class TimesheetsComponent implements OnInit {
  timesheets = signal<Timesheet[]>([]);
  loading = signal(false);
  selectedStatus = '';
  displayedColumns = ['weekPeriod', 'employeeName', 'totalHours', 'status', 'actions'];

  constructor(private timesheetService: TimesheetService) {}

  ngOnInit() {
    this.loadTimesheets();
  }

  loadTimesheets() {
    this.loading.set(true);
    const params = this.selectedStatus ? { status: this.selectedStatus } : {};

    this.timesheetService.getTimesheets(params).subscribe({
      next: (data) => {
        this.timesheets.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  createTimesheet() {
    // TODO: Open create timesheet dialog
    console.log('Create timesheet');
  }

  viewTimesheet(timesheet: Timesheet) {
    // TODO: Open timesheet detail view
    console.log('View timesheet', timesheet);
  }

  submitTimesheet(id: string) {
    this.timesheetService.submitTimesheet(id).subscribe(() => {
      this.loadTimesheets();
    });
  }

  approveTimesheet(id: string) {
    this.timesheetService.approveTimesheet(id).subscribe(() => {
      this.loadTimesheets();
    });
  }

  getStatusColor(status: string): string {
    const colors: Record<string, string> = {
      'Draft': '#9e9e9e',
      'Submitted': '#ff9800',
      'Approved': '#4caf50',
      'Rejected': '#f44336'
    };
    return colors[status] || '#9e9e9e';
  }
}
