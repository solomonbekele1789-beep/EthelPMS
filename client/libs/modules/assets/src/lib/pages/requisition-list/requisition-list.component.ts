import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatSelectModule } from '@angular/material/select';
import { TranslatePipe } from '@ngx-translate/core';
import { WarehouseService } from '../../services/warehouse.service';
import { StockRequisitionDto } from '../../models/warehouse.model';

@Component({
  selector: 'ethelpms-requisition-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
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
    <div class="page-container">
      <div class="header">
        <h2>{{ 'assets.requisitions.title' | translate }}</h2>
      </div>

      <mat-card>
        <mat-card-content>
          <div class="filter-row">
            <mat-form-field appearance="outline">
              <mat-label>{{ 'common.status' | translate }}</mat-label>
              <mat-select [(value)]="statusFilter" (selectionChange)="loadRequisitions()">
                <mat-option value="">{{ 'common.all' | translate }}</mat-option>
                <mat-option value="Pending">Pending</mat-option>
                <mat-option value="Approved">Approved</mat-option>
                <mat-option value="Fulfilled">Fulfilled</mat-option>
                <mat-option value="Cancelled">Cancelled</mat-option>
              </mat-select>
            </mat-form-field>
          </div>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (requisitions().length === 0) {
            <div class="empty-state">
              <mat-icon>request_page</mat-icon>
              <p>{{ 'assets.requisitions.noData' | translate }}</p>
            </div>
          } @else {
            <table mat-table [dataSource]="requisitions()">
              <ng-container matColumnDef="number">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.requisitions.number' | translate }}</th>
                <td mat-cell *matCellDef="let r"><strong>{{ r.requisitionNumber }}</strong></td>
              </ng-container>

              <ng-container matColumnDef="warehouse">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.warehouses.title' | translate }}</th>
                <td mat-cell *matCellDef="let r">{{ r.warehouseName || r.warehouseId }}</td>
              </ng-container>

              <ng-container matColumnDef="lines">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.requisitions.lines' | translate }}</th>
                <td mat-cell *matCellDef="let r">{{ r.lineCount }}</td>
              </ng-container>

              <ng-container matColumnDef="status">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.status' | translate }}</th>
                <td mat-cell *matCellDef="let r">
                  <mat-chip [style.background-color]="getStatusColor(r.status)" [style.color]="'white'">
                    {{ r.status }}
                  </mat-chip>
                </td>
              </ng-container>

              <ng-container matColumnDef="createdAt">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.createdAt' | translate }}</th>
                <td mat-cell *matCellDef="let r">{{ r.createdAt | date:'mediumDate' }}</td>
              </ng-container>

              <ng-container matColumnDef="actions">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.actions' | translate }}</th>
                <td mat-cell *matCellDef="let r">
                  @if (r.status === 'Pending') {
                    <button mat-icon-button color="primary" (click)="approve(r.id)" title="Approve">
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
    .page-container { padding: 24px; }
    .header {
      display: flex; justify-content: space-between; align-items: center; margin-bottom: 24px;
      h2 { margin: 0; font-size: 24px; font-weight: 500; }
    }
    .filter-row { margin-bottom: 16px; mat-form-field { width: 200px; } }
    .loading, .empty-state {
      text-align: center; padding: 48px; color: rgba(0,0,0,.6);
      mat-icon { font-size: 64px; width: 64px; height: 64px; margin-bottom: 16px; }
    }
    table { width: 100%; }
  `],
})
export default class RequisitionListComponent implements OnInit {
  requisitions = signal<StockRequisitionDto[]>([]);
  loading = signal(false);
  statusFilter = '';
  displayedColumns = ['number', 'warehouse', 'lines', 'status', 'createdAt', 'actions'];

  constructor(private warehouseService: WarehouseService) {}

  ngOnInit() { this.loadRequisitions(); }

  loadRequisitions() {
    this.loading.set(true);
    this.warehouseService.listStockRequisitions({ status: this.statusFilter || undefined }).subscribe({
      next: (data) => { this.requisitions.set(data); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  approve(id: string) {
    this.warehouseService.approveRequisition(id).subscribe(() => this.loadRequisitions());
  }

  getStatusColor(status: string): string {
    const map: Record<string, string> = {
      Pending: '#ff9800', Approved: '#4caf50', Fulfilled: '#2196f3', Cancelled: '#9e9e9e'
    };
    return map[status] || '#9e9e9e';
  }
}
