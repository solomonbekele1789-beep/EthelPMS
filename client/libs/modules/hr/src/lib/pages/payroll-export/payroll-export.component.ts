import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { TimesheetService } from '../../services/timesheet.service';
import { PayrollAllocationExport } from '../../models/timesheet.model';

@Component({
  selector: 'ethelpms-payroll-export',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatCardModule,
    MatFormFieldModule,
    MatSelectModule,
    TranslatePipe,
  ],
  template: `
    <div class="payroll-export-container">
      <div class="header">
        <h2>{{ 'hr.payrollExport.title' | translate }}</h2>
      </div>

      <mat-card>
        <mat-card-header>
          <mat-card-title>{{ 'hr.payrollExport.costAllocation' | translate }}</mat-card-title>
          <mat-card-subtitle>{{ 'hr.payrollExport.subtitle' | translate }}</mat-card-subtitle>
        </mat-card-header>
        <mat-card-content>
          <form [formGroup]="filterForm" class="filters">
            <mat-form-field appearance="outline">
              <mat-label>{{ 'hr.payrollExport.year' | translate }}</mat-label>
              <mat-select formControlName="year">
                @for (year of years; track year) {
                  <mat-option [value]="year">{{ year }}</mat-option>
                }
              </mat-select>
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'hr.payrollExport.month' | translate }}</mat-label>
              <mat-select formControlName="month">
                @for (month of months; track month.value) {
                  <mat-option [value]="month.value">{{ month.label }}</mat-option>
                }
              </mat-select>
            </mat-form-field>

            <button mat-raised-button color="primary" (click)="loadData()" [disabled]="filterForm.invalid">
              <mat-icon>search</mat-icon>
              {{ 'common.search' | translate }}
            </button>

            <button mat-raised-button color="accent" (click)="exportToCsv()" [disabled]="allocations().length === 0">
              <mat-icon>download</mat-icon>
              {{ 'hr.payrollExport.downloadCsv' | translate }}
            </button>
          </form>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (allocations().length === 0 && !loading()) {
            <div class="empty-state">
              <mat-icon>description</mat-icon>
              <p>{{ 'hr.payrollExport.noData' | translate }}</p>
              <p class="hint">{{ 'hr.payrollExport.selectPeriod' | translate }}</p>
            </div>
          } @else {
            <div class="summary">
              <h3>{{ 'hr.payrollExport.summary' | translate }}</h3>
              <div class="summary-stats">
                <div class="stat">
                  <span class="label">{{ 'hr.payrollExport.totalEmployees' | translate }}:</span>
                  <span class="value">{{ uniqueEmployees() }}</span>
                </div>
                <div class="stat">
                  <span class="label">{{ 'hr.payrollExport.totalProjects' | translate }}:</span>
                  <span class="value">{{ uniqueProjects() }}</span>
                </div>
                <div class="stat">
                  <span class="label">{{ 'hr.payrollExport.totalAllocated' | translate }}:</span>
                  <span class="value">{{ totalAllocated() | currency:'ETB':'symbol':'1.2-2' }}</span>
                </div>
              </div>
            </div>

            <table mat-table [dataSource]="allocations()">
              <ng-container matColumnDef="employeeCode">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.employeeCode' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">{{ allocation.employeeCode }}</td>
              </ng-container>

              <ng-container matColumnDef="employeeName">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.employeeName' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">{{ allocation.employeeName }}</td>
              </ng-container>

              <ng-container matColumnDef="projectCode">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.projectCode' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">{{ allocation.projectCode }}</td>
              </ng-container>

              <ng-container matColumnDef="fundCode">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.fundCode' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">{{ allocation.fundCode }}</td>
              </ng-container>

              <ng-container matColumnDef="effortPercentage">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.effortPercentage' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">{{ allocation.effortPercentage | number:'1.2-2' }}%</td>
              </ng-container>

              <ng-container matColumnDef="monthlySalary">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.monthlySalary' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">{{ allocation.monthlySalary | currency:'ETB':'symbol':'1.2-2' }}</td>
              </ng-container>

              <ng-container matColumnDef="allocatedAmount">
                <th mat-header-cell *matHeaderCellDef>{{ 'hr.payrollExport.allocatedAmount' | translate }}</th>
                <td mat-cell *matCellDef="let allocation">
                  <strong>{{ allocation.allocatedAmount | currency:'ETB':'symbol':'1.2-2' }}</strong>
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
    .payroll-export-container {
      padding: 24px;
    }

    .header {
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
      align-items: flex-start;

      mat-form-field {
        width: 150px;
      }
    }

    .summary {
      margin-bottom: 24px;
      padding: 16px;
      background-color: #f5f5f5;
      border-radius: 8px;

      h3 {
        margin: 0 0 16px 0;
        font-size: 18px;
        font-weight: 500;
      }
    }

    .summary-stats {
      display: flex;
      gap: 32px;

      .stat {
        display: flex;
        flex-direction: column;
        gap: 4px;

        .label {
          font-size: 14px;
          color: rgba(0, 0, 0, 0.6);
        }

        .value {
          font-size: 20px;
          font-weight: 500;
          color: #1976d2;
        }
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

      .hint {
        margin-top: 8px;
        font-size: 14px;
      }
    }

    table {
      width: 100%;
    }

    strong {
      color: #1976d2;
    }
  `],
})
export class PayrollExportComponent implements OnInit {
  allocations = signal<PayrollAllocationExport[]>([]);
  loading = signal(false);
  displayedColumns = ['employeeCode', 'employeeName', 'projectCode', 'fundCode', 'effortPercentage', 'monthlySalary', 'allocatedAmount'];

  filterForm = new FormGroup({
    year: new FormControl(new Date().getFullYear(), Validators.required),
    month: new FormControl(new Date().getMonth() + 1, Validators.required)
  });

  years: number[] = [];
  months = [
    { value: 1, label: 'January' },
    { value: 2, label: 'February' },
    { value: 3, label: 'March' },
    { value: 4, label: 'April' },
    { value: 5, label: 'May' },
    { value: 6, label: 'June' },
    { value: 7, label: 'July' },
    { value: 8, label: 'August' },
    { value: 9, label: 'September' },
    { value: 10, label: 'October' },
    { value: 11, label: 'November' },
    { value: 12, label: 'December' },
  ];

  constructor(private timesheetService: TimesheetService) {}

  ngOnInit() {
    // Generate years (current year + 2 years back and 1 year forward)
    const currentYear = new Date().getFullYear();
    for (let i = currentYear - 2; i <= currentYear + 1; i++) {
      this.years.push(i);
    }
  }

  loadData() {
    if (this.filterForm.invalid) return;

    const { year, month } = this.filterForm.value;
    this.loading.set(true);

    this.timesheetService.getPayrollAllocationData(year!, month!).subscribe({
      next: (data) => {
        this.allocations.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  exportToCsv() {
    const { year, month } = this.filterForm.value;

    this.timesheetService.exportPayrollAllocation(year!, month!).subscribe(blob => {
      const url = window.URL.createObjectURL(blob);
      const link = document.createElement('a');
      link.href = url;
      link.download = `payroll_allocation_${year}_${month?.toString().padStart(2, '0')}.csv`;
      link.click();
      window.URL.revokeObjectURL(url);
    });
  }

  uniqueEmployees(): number {
    return new Set(this.allocations().map(a => a.employeeCode)).size;
  }

  uniqueProjects(): number {
    return new Set(this.allocations().map(a => a.projectCode)).size;
  }

  totalAllocated(): number {
    return this.allocations().reduce((sum, a) => sum + a.allocatedAmount, 0);
  }
}
