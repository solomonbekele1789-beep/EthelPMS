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
import { StockTransferDto } from '../../models/warehouse.model';

@Component({
  selector: 'ethelpms-transfer-list',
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
        <h2>{{ 'assets.transfers.title' | translate }}</h2>
        <button mat-raised-button color="primary" (click)="createTransfer()">
          <mat-icon>swap_horiz</mat-icon>
          {{ 'assets.transfers.new' | translate }}
        </button>
      </div>

      <mat-card>
        <mat-card-content>
          <div class="filter-row">
            <mat-form-field appearance="outline">
              <mat-label>{{ 'common.status' | translate }}</mat-label>
              <mat-select [(value)]="statusFilter" (selectionChange)="loadTransfers()">
                <mat-option value="">{{ 'common.all' | translate }}</mat-option>
                <mat-option value="Pending">Pending</mat-option>
                <mat-option value="Completed">Completed</mat-option>
                <mat-option value="Cancelled">Cancelled</mat-option>
              </mat-select>
            </mat-form-field>
          </div>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (transfers().length === 0) {
            <div class="empty-state">
              <mat-icon>swap_horiz</mat-icon>
              <p>{{ 'assets.transfers.noData' | translate }}</p>
            </div>
          } @else {
            <table mat-table [dataSource]="transfers()">
              <ng-container matColumnDef="number">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.transfers.number' | translate }}</th>
                <td mat-cell *matCellDef="let t"><strong>{{ t.transferNumber }}</strong></td>
              </ng-container>

              <ng-container matColumnDef="from">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.transfers.from' | translate }}</th>
                <td mat-cell *matCellDef="let t">{{ t.fromWarehouseName || t.fromWarehouseId }}</td>
              </ng-container>

              <ng-container matColumnDef="to">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.transfers.to' | translate }}</th>
                <td mat-cell *matCellDef="let t">{{ t.toWarehouseName || t.toWarehouseId }}</td>
              </ng-container>

              <ng-container matColumnDef="date">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.transfers.date' | translate }}</th>
                <td mat-cell *matCellDef="let t">{{ t.transferDate | date:'mediumDate' }}</td>
              </ng-container>

              <ng-container matColumnDef="status">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.status' | translate }}</th>
                <td mat-cell *matCellDef="let t">
                  <mat-chip [style.background-color]="getStatusColor(t.status)" [style.color]="'white'">
                    {{ t.status }}
                  </mat-chip>
                </td>
              </ng-container>

              <ng-container matColumnDef="notes">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.notes' | translate }}</th>
                <td mat-cell *matCellDef="let t">{{ t.notes || '-' }}</td>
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
export default class TransferListComponent implements OnInit {
  transfers = signal<StockTransferDto[]>([]);
  loading = signal(false);
  statusFilter = '';
  displayedColumns = ['number', 'from', 'to', 'date', 'status', 'notes'];

  constructor(private warehouseService: WarehouseService) {}

  ngOnInit() { this.loadTransfers(); }

  loadTransfers() {
    this.loading.set(true);
    this.warehouseService.listStockTransfers({ status: this.statusFilter || undefined }).subscribe({
      next: (data) => { this.transfers.set(data); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  createTransfer() {
    // TODO: open create transfer dialog
    console.log('create transfer');
  }

  getStatusColor(status: string): string {
    const map: Record<string, string> = {
      Pending: '#ff9800', Completed: '#4caf50', Cancelled: '#9e9e9e'
    };
    return map[status] || '#9e9e9e';
  }
}
