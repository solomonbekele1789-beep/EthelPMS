import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatButtonModule } from '@angular/material/button';
import { AlertThreshold, MonitoringStore } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-threshold-config',
  standalone: true,
  imports: [
    FormsModule,
    MatCardModule,
    MatTableModule,
    MatInputModule,
    MatSlideToggleModule,
    MatButtonModule,
  ],
  template: `
    <div class="page">
      <div class="page-header">
        <h1>Alert Threshold Configuration</h1>
      </div>

      <mat-card class="table-card">
        <table mat-table [dataSource]="store.thresholds()" class="full-width">
          <ng-container matColumnDef="metricName">
            <th mat-header-cell *matHeaderCellDef>Metric</th>
            <td mat-cell *matCellDef="let row"><strong>{{ row.metricName }}</strong></td>
          </ng-container>

          <ng-container matColumnDef="warningThreshold">
            <th mat-header-cell *matHeaderCellDef>Warning %</th>
            <td mat-cell *matCellDef="let row">
              <input class="num-input" type="number" [(ngModel)]="row.warningThreshold" />
            </td>
          </ng-container>

          <ng-container matColumnDef="criticalThreshold">
            <th mat-header-cell *matHeaderCellDef>Critical %</th>
            <td mat-cell *matCellDef="let row">
              <input class="num-input" type="number" [(ngModel)]="row.criticalThreshold" />
            </td>
          </ng-container>

          <ng-container matColumnDef="evaluationWindowMinutes">
            <th mat-header-cell *matHeaderCellDef>Window (min)</th>
            <td mat-cell *matCellDef="let row">
              <input class="num-input" type="number" [(ngModel)]="row.evaluationWindowMinutes" />
            </td>
          </ng-container>

          <ng-container matColumnDef="consecutiveBreachesForIncident">
            <th mat-header-cell *matHeaderCellDef>Breaches</th>
            <td mat-cell *matCellDef="let row">
              <input class="num-input" type="number" [(ngModel)]="row.consecutiveBreachesForIncident" />
            </td>
          </ng-container>

          <ng-container matColumnDef="isEnabled">
            <th mat-header-cell *matHeaderCellDef>Enabled</th>
            <td mat-cell *matCellDef="let row">
              <mat-slide-toggle [(ngModel)]="row.isEnabled"></mat-slide-toggle>
            </td>
          </ng-container>

          <ng-container matColumnDef="actions">
            <th mat-header-cell *matHeaderCellDef>Action</th>
            <td mat-cell *matCellDef="let row">
              <button mat-flat-button color="primary" (click)="save(row)">Save</button>
            </td>
          </ng-container>

          <tr mat-header-row *matHeaderRowDef="columns"></tr>
          <tr mat-row *matRowDef="let row; columns: columns"></tr>
        </table>
      </mat-card>
    </div>
  `,
  styles: [`
    .page { display: flex; flex-direction: column; gap: 16px; }
    .page-header h1 { margin: 0; font-size: 24px; }
    .table-card { overflow-x: auto; padding: 12px; }
    .full-width { width: 100%; }
    .num-input { width: 80px; padding: 6px; border: 1px solid #cbd5e1; border-radius: 4px; }
  `],
})
export default class ThresholdConfigComponent implements OnInit {
  readonly store = inject(MonitoringStore);
  readonly columns = [
    'metricName',
    'warningThreshold',
    'criticalThreshold',
    'evaluationWindowMinutes',
    'consecutiveBreachesForIncident',
    'isEnabled',
    'actions',
  ];

  ngOnInit(): void {
    this.store.loadAlertThresholds();
  }

  save(row: AlertThreshold): void {
    this.store.updateAlertThreshold(row.id, {
      warningThreshold: Number(row.warningThreshold),
      criticalThreshold: Number(row.criticalThreshold),
      evaluationWindowMinutes: Number(row.evaluationWindowMinutes),
      consecutiveBreachesForIncident: Number(row.consecutiveBreachesForIncident),
      isEnabled: row.isEnabled,
    });
  }
}
