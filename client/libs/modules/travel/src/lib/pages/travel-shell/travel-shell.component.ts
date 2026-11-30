import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTabsModule } from '@angular/material/tabs';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { TravelApiService } from '../../services/travel-api.service';
import {
  TravelRequest,
  TravelRequestStatus,
  PerDiemRate,
  ExpenseSettlement,
  MissionReport,
} from '../../models/travel.models';

@Component({
  selector: 'ethelpms-travel-shell',
  standalone: true,
  imports: [
    CommonModule,
    MatTabsModule,
    MatCardModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatProgressBarModule,
    MatFormFieldModule,
    MatSelectModule,
    TranslatePipe,
  ],
  template: `
    <div class="travel-container">
      <h1>{{ 'travel.title' | translate }}</h1>

      <!-- KPI Strip -->
      <div class="kpi-strip">
        <mat-card class="kpi-card">
          <div class="kpi-label">{{ 'travel.kpi.pending' | translate }}</div>
          <div class="kpi-value">{{ kpiPending() }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">{{ 'travel.kpi.active' | translate }}</div>
          <div class="kpi-value">{{ kpiActive() }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">{{ 'travel.kpi.unsettled' | translate }}</div>
          <div class="kpi-value warn">{{ kpiUnsettled() }}</div>
        </mat-card>
        <mat-card class="kpi-card">
          <div class="kpi-label">{{ 'travel.kpi.pendingSettlements' | translate }}</div>
          <div class="kpi-value">{{ kpiPendingSettlements() }}</div>
        </mat-card>
      </div>

      <!-- Tabs -->
      <mat-tab-group>

        <!-- TRAVEL REQUESTS TAB -->
        <mat-tab [label]="'travel.tabs.requests' | translate">
          <div class="tab-content">
            <div class="tab-actions">
              <mat-form-field appearance="outline" class="filter-field">
                <mat-label>{{ 'common.status' | translate }}</mat-label>
                <mat-select [(value)]="requestStatusFilter" (selectionChange)="filterRequests()">
                  <mat-option value="">{{ 'common.all' | translate }}</mat-option>
                  <mat-option [value]="1">Draft</mat-option>
                  <mat-option [value]="2">Submitted</mat-option>
                  <mat-option [value]="3">Approved</mat-option>
                  <mat-option [value]="4">Advance Issued</mat-option>
                  <mat-option [value]="5">Completed</mat-option>
                  <mat-option [value]="6">Settled</mat-option>
                  <mat-option [value]="7">Rejected</mat-option>
                </mat-select>
              </mat-form-field>
              <button mat-raised-button color="primary" (click)="createRequest()">
                <mat-icon>add</mat-icon>
                {{ 'travel.requests.new' | translate }}
              </button>
            </div>

            @if (requestsLoading()) {
              <mat-progress-bar mode="indeterminate"></mat-progress-bar>
            } @else if (filteredRequests().length === 0) {
              <div class="empty-state">
                <mat-icon>flight</mat-icon>
                <p>{{ 'travel.requests.noData' | translate }}</p>
              </div>
            } @else {
              <table mat-table [dataSource]="filteredRequests()">
                <ng-container matColumnDef="number">
                  <th mat-header-cell *matHeaderCellDef>Request #</th>
                  <td mat-cell *matCellDef="let r"><strong>{{ r.requestNumber }}</strong></td>
                </ng-container>
                <ng-container matColumnDef="route">
                  <th mat-header-cell *matHeaderCellDef>Route</th>
                  <td mat-cell *matCellDef="let r">{{ r.origin }} → {{ r.destination }}</td>
                </ng-container>
                <ng-container matColumnDef="dates">
                  <th mat-header-cell *matHeaderCellDef>Dates</th>
                  <td mat-cell *matCellDef="let r">
                    {{ r.departureDate | date:'shortDate' }} – {{ r.returnDate | date:'shortDate' }}
                    <span class="days-badge">{{ r.totalDays }}d</span>
                  </td>
                </ng-container>
                <ng-container matColumnDef="cost">
                  <th mat-header-cell *matHeaderCellDef>Est. Cost</th>
                  <td mat-cell *matCellDef="let r">{{ r.totalEstimatedCost | number:'1.2-2' }} {{ r.currencyCode }}</td>
                </ng-container>
                <ng-container matColumnDef="status">
                  <th mat-header-cell *matHeaderCellDef>Status</th>
                  <td mat-cell *matCellDef="let r">
                    <mat-chip [style.background-color]="getRequestStatusColor(r.status)" [style.color]="'white'">
                      {{ getRequestStatusLabel(r.status) }}
                    </mat-chip>
                  </td>
                </ng-container>
                <ng-container matColumnDef="actions">
                  <th mat-header-cell *matHeaderCellDef></th>
                  <td mat-cell *matCellDef="let r">
                    @if (r.status === 1) {
                      <button mat-icon-button color="primary" (click)="submitRequest(r.id)" title="Submit">
                        <mat-icon>send</mat-icon>
                      </button>
                    }
                    @if (r.status === 2) {
                      <button mat-icon-button color="primary" (click)="approveRequest(r.id)" title="Approve">
                        <mat-icon>check_circle</mat-icon>
                      </button>
                    }
                  </td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="requestColumns"></tr>
                <tr mat-row *matRowDef="let row; columns: requestColumns;"></tr>
              </table>
            }
          </div>
        </mat-tab>

        <!-- PER DIEM RATES TAB -->
        <mat-tab [label]="'travel.tabs.perDiem' | translate">
          <div class="tab-content">
            <div class="tab-actions">
              <button mat-raised-button color="primary" (click)="createPerDiemRate()">
                <mat-icon>add</mat-icon>
                {{ 'travel.perDiem.new' | translate }}
              </button>
            </div>

            @if (perDiemLoading()) {
              <mat-progress-bar mode="indeterminate"></mat-progress-bar>
            } @else if (perDiemRates().length === 0) {
              <div class="empty-state">
                <mat-icon>attach_money</mat-icon>
                <p>{{ 'travel.perDiem.noData' | translate }}</p>
              </div>
            } @else {
              <table mat-table [dataSource]="perDiemRates()">
                <ng-container matColumnDef="location">
                  <th mat-header-cell *matHeaderCellDef>Location</th>
                  <td mat-cell *matCellDef="let r"><strong>{{ r.locationName }}</strong></td>
                </ng-container>
                <ng-container matColumnDef="travelType">
                  <th mat-header-cell *matHeaderCellDef>Travel Type</th>
                  <td mat-cell *matCellDef="let r">
                    <mat-chip>{{ getTravelTypeLabel(r.travelType) }}</mat-chip>
                  </td>
                </ng-container>
                <ng-container matColumnDef="lodging">
                  <th mat-header-cell *matHeaderCellDef>Lodging/Day</th>
                  <td mat-cell *matCellDef="let r">{{ r.dailyLodgingRate | number:'1.2-2' }} {{ r.currencyCode }}</td>
                </ng-container>
                <ng-container matColumnDef="meals">
                  <th mat-header-cell *matHeaderCellDef>Meals/Day</th>
                  <td mat-cell *matCellDef="let r">{{ r.dailyMealRate | number:'1.2-2' }} {{ r.currencyCode }}</td>
                </ng-container>
                <ng-container matColumnDef="incidentals">
                  <th mat-header-cell *matHeaderCellDef>Incidentals/Day</th>
                  <td mat-cell *matCellDef="let r">{{ r.dailyIncidentalRate | number:'1.2-2' }} {{ r.currencyCode }}</td>
                </ng-container>
                <ng-container matColumnDef="total">
                  <th mat-header-cell *matHeaderCellDef>Total/Day</th>
                  <td mat-cell *matCellDef="let r"><strong>{{ r.totalDailyRate | number:'1.2-2' }} {{ r.currencyCode }}</strong></td>
                </ng-container>
                <ng-container matColumnDef="effective">
                  <th mat-header-cell *matHeaderCellDef>Effective From</th>
                  <td mat-cell *matCellDef="let r">{{ r.effectiveFrom | date:'mediumDate' }}</td>
                </ng-container>
                <ng-container matColumnDef="active">
                  <th mat-header-cell *matHeaderCellDef>Active</th>
                  <td mat-cell *matCellDef="let r">
                    <mat-chip [style.background-color]="r.isActive ? '#4caf50' : '#9e9e9e'" [style.color]="'white'">
                      {{ r.isActive ? 'Active' : 'Inactive' }}
                    </mat-chip>
                  </td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="perDiemColumns"></tr>
                <tr mat-row *matRowDef="let row; columns: perDiemColumns;"></tr>
              </table>
            }
          </div>
        </mat-tab>

        <!-- EXPENSE SETTLEMENTS TAB -->
        <mat-tab [label]="'travel.tabs.settlements' | translate">
          <div class="tab-content">
            <div class="tab-actions">
              <button mat-raised-button color="primary" (click)="createSettlement()">
                <mat-icon>add</mat-icon>
                {{ 'travel.settlements.new' | translate }}
              </button>
            </div>

            @if (settlementsLoading()) {
              <mat-progress-bar mode="indeterminate"></mat-progress-bar>
            } @else if (settlements().length === 0) {
              <div class="empty-state">
                <mat-icon>receipt_long</mat-icon>
                <p>{{ 'travel.settlements.noData' | translate }}</p>
              </div>
            } @else {
              <table mat-table [dataSource]="settlements()">
                <ng-container matColumnDef="number">
                  <th mat-header-cell *matHeaderCellDef>Settlement #</th>
                  <td mat-cell *matCellDef="let s"><strong>{{ s.settlementNumber }}</strong></td>
                </ng-container>
                <ng-container matColumnDef="actualTotal">
                  <th mat-header-cell *matHeaderCellDef>Total Actual</th>
                  <td mat-cell *matCellDef="let s">{{ s.totalActualExpense | number:'1.2-2' }}</td>
                </ng-container>
                <ng-container matColumnDef="advance">
                  <th mat-header-cell *matHeaderCellDef>Advance</th>
                  <td mat-cell *matCellDef="let s">{{ s.advanceDeducted | number:'1.2-2' }}</td>
                </ng-container>
                <ng-container matColumnDef="netPayable">
                  <th mat-header-cell *matHeaderCellDef>Net Payable</th>
                  <td mat-cell *matCellDef="let s">
                    <span [class.positive]="s.netPayableToEmployee > 0">
                      {{ s.netPayableToEmployee | number:'1.2-2' }}
                    </span>
                  </td>
                </ng-container>
                <ng-container matColumnDef="netRefundable">
                  <th mat-header-cell *matHeaderCellDef>Net Refundable</th>
                  <td mat-cell *matCellDef="let s">
                    <span [class.refundable]="s.netRefundableByEmployee > 0">
                      {{ s.netRefundableByEmployee | number:'1.2-2' }}
                    </span>
                  </td>
                </ng-container>
                <ng-container matColumnDef="status">
                  <th mat-header-cell *matHeaderCellDef>Status</th>
                  <td mat-cell *matCellDef="let s">
                    <mat-chip [style.background-color]="getSettlementStatusColor(s.status)" [style.color]="'white'">
                      {{ getSettlementStatusLabel(s.status) }}
                    </mat-chip>
                  </td>
                </ng-container>
                <ng-container matColumnDef="actions">
                  <th mat-header-cell *matHeaderCellDef></th>
                  <td mat-cell *matCellDef="let s">
                    @if (s.status === 2) {
                      <button mat-icon-button color="primary" title="Approve">
                        <mat-icon>check_circle</mat-icon>
                      </button>
                    }
                  </td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="settlementColumns"></tr>
                <tr mat-row *matRowDef="let row; columns: settlementColumns;"></tr>
              </table>
            }
          </div>
        </mat-tab>

        <!-- MISSION REPORTS TAB -->
        <mat-tab [label]="'travel.tabs.missionReports' | translate">
          <div class="tab-content">
            <div class="tab-actions">
              <button mat-raised-button color="primary" (click)="createMissionReport()">
                <mat-icon>add</mat-icon>
                {{ 'travel.missionReports.new' | translate }}
              </button>
            </div>

            @if (missionReportsLoading()) {
              <mat-progress-bar mode="indeterminate"></mat-progress-bar>
            } @else if (missionReports().length === 0) {
              <div class="empty-state">
                <mat-icon>article</mat-icon>
                <p>{{ 'travel.missionReports.noData' | translate }}</p>
              </div>
            } @else {
              <div class="reports-list">
                @for (report of missionReports(); track report.id) {
                  <mat-card class="report-card">
                    <mat-card-header>
                      <mat-card-subtitle>Submitted: {{ report.submittedAt | date:'mediumDate' }}</mat-card-subtitle>
                    </mat-card-header>
                    <mat-card-content>
                      <div class="report-section">
                        <h4>{{ 'travel.missionReports.summary' | translate }}</h4>
                        <p>{{ report.executiveSummary }}</p>
                      </div>
                      @if (report.followUpActions) {
                        <div class="report-section">
                          <h4>{{ 'travel.missionReports.followUp' | translate }}</h4>
                          <p>{{ report.followUpActions }}</p>
                        </div>
                      }
                    </mat-card-content>
                  </mat-card>
                }
              </div>
            }
          </div>
        </mat-tab>

      </mat-tab-group>
    </div>
  `,
  styles: [`
    .travel-container { padding: 24px; }
    h1 { margin: 0 0 24px; font-size: 24px; font-weight: 500; }

    .kpi-strip {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(180px, 1fr));
      gap: 16px;
      margin-bottom: 24px;
    }
    .kpi-card { padding: 16px; }
    .kpi-label { font-size: 12px; color: rgba(0,0,0,.6); margin-bottom: 8px; }
    .kpi-value { font-size: 32px; font-weight: 700; color: #1976d2; }
    .kpi-value.warn { color: #f44336; }

    .tab-content { padding: 24px 0; }
    .tab-actions {
      display: flex; gap: 16px; align-items: center; margin-bottom: 16px; flex-wrap: wrap;
    }
    .filter-field { width: 180px; }

    .empty-state {
      text-align: center; padding: 48px; color: rgba(0,0,0,.6);
      mat-icon { font-size: 64px; width: 64px; height: 64px; margin-bottom: 16px; }
    }

    table { width: 100%; }

    .days-badge {
      background: #e3f2fd; color: #1565c0; border-radius: 10px;
      padding: 2px 8px; font-size: 11px; margin-left: 6px;
    }

    .positive { color: #2e7d32; font-weight: 600; }
    .refundable { color: #c62828; font-weight: 600; }

    .reports-list { display: flex; flex-direction: column; gap: 16px; }
    .report-card { }
    .report-section {
      margin-bottom: 12px;
      h4 { margin: 0 0 4px; font-size: 14px; font-weight: 600; color: #1976d2; }
      p { margin: 0; color: rgba(0,0,0,.87); line-height: 1.6; }
    }
  `],
})
export class TravelShellComponent implements OnInit {
  // Signals
  travelRequests = signal<TravelRequest[]>([]);
  filteredRequests = signal<TravelRequest[]>([]);
  perDiemRates = signal<PerDiemRate[]>([]);
  settlements = signal<ExpenseSettlement[]>([]);
  missionReports = signal<MissionReport[]>([]);

  requestsLoading = signal(false);
  perDiemLoading = signal(false);
  settlementsLoading = signal(false);
  missionReportsLoading = signal(false);

  requestStatusFilter: number | '' = '';

  // KPIs (computed from loaded data)
  kpiPending = signal(0);
  kpiActive = signal(0);
  kpiUnsettled = signal(0);
  kpiPendingSettlements = signal(0);

  // Table columns
  requestColumns = ['number', 'route', 'dates', 'cost', 'status', 'actions'];
  perDiemColumns = ['location', 'travelType', 'lodging', 'meals', 'incidentals', 'total', 'effective', 'active'];
  settlementColumns = ['number', 'actualTotal', 'advance', 'netPayable', 'netRefundable', 'status', 'actions'];

  constructor(private travelService: TravelApiService) {}

  ngOnInit() {
    this.loadRequests();
    this.loadPerDiemRates();
    this.loadSettlements();
    this.loadMissionReports();
  }

  loadRequests() {
    this.requestsLoading.set(true);
    this.travelService.getTravelRequests().subscribe({
      next: (data) => {
        this.travelRequests.set(data);
        this.filterRequests();
        this.kpiPending.set(data.filter(r => r.status === 2).length);
        this.kpiActive.set(data.filter(r => r.status === 3 || r.status === 4).length);
        this.requestsLoading.set(false);
      },
      error: () => this.requestsLoading.set(false),
    });
  }

  filterRequests() {
    if (this.requestStatusFilter === '') {
      this.filteredRequests.set(this.travelRequests());
    } else {
      this.filteredRequests.set(this.travelRequests().filter(r => r.status === this.requestStatusFilter));
    }
  }

  loadPerDiemRates() {
    this.perDiemLoading.set(true);
    this.travelService.getPerDiemRates().subscribe({
      next: (data) => { this.perDiemRates.set(data); this.perDiemLoading.set(false); },
      error: () => this.perDiemLoading.set(false),
    });
  }

  loadSettlements() {
    this.settlementsLoading.set(true);
    this.travelService.getSettlements().subscribe({
      next: (data) => {
        this.settlements.set(data);
        this.kpiUnsettled.set(data.filter(s => s.status < 3).length);
        this.kpiPendingSettlements.set(data.filter(s => s.status === 2).length);
        this.settlementsLoading.set(false);
      },
      error: () => this.settlementsLoading.set(false),
    });
  }

  loadMissionReports() {
    this.missionReportsLoading.set(true);
    this.travelService.getMissionReports().subscribe({
      next: (data) => { this.missionReports.set(data); this.missionReportsLoading.set(false); },
      error: () => this.missionReportsLoading.set(false),
    });
  }

  createRequest() { console.log('create travel request'); }
  createPerDiemRate() { console.log('create per diem rate'); }
  createSettlement() { console.log('create settlement'); }
  createMissionReport() { console.log('create mission report'); }

  submitRequest(id: string) {
    this.travelService.submitTravelRequest(id).subscribe(() => this.loadRequests());
  }

  approveRequest(id: string) {
    this.travelService.approveTravelRequest(id, '').subscribe(() => this.loadRequests());
  }

  getRequestStatusLabel(status: number): string {
    const labels: Record<number, string> = {
      1: 'Draft', 2: 'Submitted', 3: 'Approved', 4: 'Advance Issued',
      5: 'Completed', 6: 'Settled', 7: 'Rejected', 8: 'Cancelled'
    };
    return labels[status] || 'Unknown';
  }

  getRequestStatusColor(status: number): string {
    const colors: Record<number, string> = {
      1: '#9e9e9e', 2: '#ff9800', 3: '#4caf50', 4: '#2196f3',
      5: '#1976d2', 6: '#388e3c', 7: '#f44336', 8: '#757575'
    };
    return colors[status] || '#9e9e9e';
  }

  getSettlementStatusLabel(status: number): string {
    const labels: Record<number, string> = {
      1: 'Draft', 2: 'Submitted', 3: 'Approved', 4: 'Settled'
    };
    return labels[status] || 'Unknown';
  }

  getSettlementStatusColor(status: number): string {
    const colors: Record<number, string> = {
      1: '#9e9e9e', 2: '#ff9800', 3: '#4caf50', 4: '#388e3c'
    };
    return colors[status] || '#9e9e9e';
  }

  getTravelTypeLabel(type: number): string {
    const labels: Record<number, string> = { 1: 'Domestic Field', 2: 'Domestic Regional', 3: 'International' };
    return labels[type] || 'Unknown';
  }
}
