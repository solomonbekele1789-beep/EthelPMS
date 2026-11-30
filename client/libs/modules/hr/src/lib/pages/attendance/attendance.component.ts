import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { TranslatePipe } from '@ngx-translate/core';
import { TimesheetService } from '../../services/timesheet.service';
import { AttendanceRecord } from '../../models/timesheet.model';

@Component({
  selector: 'ethelpms-attendance',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatCardModule,
    MatDatepickerModule,
    MatFormFieldModule,
    MatInputModule,
    TranslatePipe,
  ],
  template: `
    <div class="attendance-container">
      <div class="header">
        <h2>{{ 'hr.attendance.title' | translate }}</h2>
        <button mat-raised-button color="primary" (click)="recordAttendance()">
          <mat-icon>add</mat-icon>
          {{ 'hr.attendance.record' | translate }}
        </button>
      </div>

      <mat-card>
        <mat-card-content>
          <div class="filters">
            <mat-form-field appearance="outline">
              <mat-label>{{ 'hr.attendance.startDate' | translate }}</mat-label>
              <input matInput [matDatepicker]="startPicker" [(ngModel)]="startDate" (dateChange)="loadAttendance()">
              <mat-datepicker-toggle matIconSuffix [for]="startPicker"></mat-datepicker-toggle>
              <mat-datepicker #startPicker></mat-datepicker>
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'hr.attendance.endDate' | translate }}</mat-label>
              <input matInput [matDatepicker]="endPicker" [(ngModel)]="endDate" (dateChange)="loadAttendance()">
              <mat-datepicker-toggle matIconSuffix [for]="endPicker"></mat-datepicker-toggle>
              <mat-datepicker #endPicker></mat-datepicker>
            </mat-form-field>
          </div>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (attendance().length === 0) {
            <div class="empty-state">
              <mat-icon>event_available</mat-icon>
              <p>{{ 'hr.attendance.noData' | translate }}</p>
            </div>
          } @else {
            <table mat-table [dataSource]="attendance()">
              <ng-container matColumnDef="date">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.attendance.date' | translate }}</th>
                <td mat-cell *matCellDef="let record">{{ record.date | date:'fullDate' }}</td>
              </ng-container>

              <ng-container matColumnDef="employeeName">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.attendance.employee' | translate }}</th>
                <td mat-cell *matCellDef="let record">{{ record.employeeName }}</td>
              </ng-container>

              <ng-container matColumnDef="checkIn">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.attendance.checkIn' | translate }}</th>
                <td mat-cell *matCellDef="let record">
                  {{ record.checkInTime ? (record.checkInTime | date:'shortTime') : '-' }}
                </td>
              </ng-container>

              <ng-container matColumnDef="checkOut">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.attendance.checkOut' | translate }}</th>
                <td mat-cell *matCellDef="let record">
                  {{ record.checkOutTime ? (record.checkOutTime | date:'shortTime') : '-' }}
                </td>
              </ng-container>

              <ng-container matColumnDef="workedHours">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.attendance.workedHours' | translate }}</th>
                <td mat-cell *matCellDef="let record">
                  {{ record.workedHours ? (record.workedHours + ' hrs') : '-' }}
                </td>
              </ng-container>

              <ng-container matColumnDef="status">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.status' | translate }}</th>
                <td mat-cell *matCellDef="let record">
                  <mat-chip [style.background-color]="getStatusColor(record.status)">
                    {{ record.status }}
                  </mat-chip>
                </td>
              </ng-container>

              <ng-container matColumnDef="actions">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.actions' | translate }}</th>
                <td mat-cell *matCellDef="let record">
                  <button mat-icon-button (click)="viewRecord(record)">
                    <mat-icon>visibility</mat-icon>
                  </button>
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
    .attendance-container {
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
export class AttendanceComponent implements OnInit {
  attendance = signal<AttendanceRecord[]>([]);
  loading = signal(false);
  startDate?: Date;
  endDate?: Date;
  displayedColumns = ['date', 'employeeName', 'checkIn', 'checkOut', 'workedHours', 'status', 'actions'];

  constructor(private timesheetService: TimesheetService) {}

  ngOnInit() {
    this.loadAttendance();
  }

  loadAttendance() {
    this.loading.set(true);
    const params: any = {};
    if (this.startDate) params.startDate = this.startDate.toISOString();
    if (this.endDate) params.endDate = this.endDate.toISOString();

    this.timesheetService.getAttendanceRecords(params).subscribe({
      next: (data) => {
        this.attendance.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  recordAttendance() {
    // TODO: Open record attendance dialog
    console.log('Record attendance');
  }

  viewRecord(record: AttendanceRecord) {
    // TODO: Open attendance detail view
    console.log('View record', record);
  }

  getStatusColor(status: string): string {
    const colors: Record<string, string> = {
      'Present': '#4caf50',
      'Remote': '#2196f3',
      'OnLeave': '#ff9800',
      'Absent': '#f44336',
      'Holiday': '#9c27b0'
    };
    return colors[status] || '#9e9e9e';
  }
}
