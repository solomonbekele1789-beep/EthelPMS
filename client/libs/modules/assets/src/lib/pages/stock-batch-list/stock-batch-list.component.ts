import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { TranslatePipe } from '@ngx-translate/core';
import { WarehouseService } from '../../services/warehouse.service';
import { StockBatchDto } from '../../models/warehouse.model';

@Component({
  selector: 'ethelpms-stock-batch-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    FormsModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatCardModule,
    MatCheckboxModule,
    TranslatePipe,
  ],
  template: `
    <div class="page-container">
      <div class="header">
        <h2>{{ 'assets.stockBatches.title' | translate }}</h2>
      </div>

      <mat-card>
        <mat-card-content>
          <div class="filter-row">
            <mat-checkbox [(ngModel)]="expiringOnly" (change)="loadBatches()">
              {{ 'assets.stockBatches.expiringOnly' | translate }}
            </mat-checkbox>
          </div>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (batches().length === 0) {
            <div class="empty-state">
              <mat-icon>inventory_2</mat-icon>
              <p>{{ 'assets.stockBatches.noData' | translate }}</p>
            </div>
          } @else {
            <table mat-table [dataSource]="batches()">
              <ng-container matColumnDef="batchNumber">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.stockBatches.batchNumber' | translate }}</th>
                <td mat-cell *matCellDef="let b"><strong>{{ b.batchNumber }}</strong></td>
              </ng-container>

              <ng-container matColumnDef="warehouse">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.warehouses.title' | translate }}</th>
                <td mat-cell *matCellDef="let b">{{ b.warehouseName || b.warehouseId }}</td>
              </ng-container>

              <ng-container matColumnDef="quantity">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.stockBatches.quantity' | translate }}</th>
                <td mat-cell *matCellDef="let b">{{ b.quantityAvailable | number:'1.0-4' }}</td>
              </ng-container>

              <ng-container matColumnDef="unitCost">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.stockBatches.unitCost' | translate }}</th>
                <td mat-cell *matCellDef="let b">{{ b.unitCost | number:'1.2-2' }} {{ b.currencyCode }}</td>
              </ng-container>

              <ng-container matColumnDef="receivedDate">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.stockBatches.received' | translate }}</th>
                <td mat-cell *matCellDef="let b">{{ b.receivedDate | date:'mediumDate' }}</td>
              </ng-container>

              <ng-container matColumnDef="expiryDate">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.stockBatches.expiry' | translate }}</th>
                <td mat-cell *matCellDef="let b">
                  @if (b.expiryDate) {
                    <span [class.expiring]="b.isExpiringSoon" [class.expired]="b.isExpired">
                      {{ b.expiryDate | date:'mediumDate' }}
                    </span>
                  } @else {
                    <span>-</span>
                  }
                </td>
              </ng-container>

              <ng-container matColumnDef="status">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.status' | translate }}</th>
                <td mat-cell *matCellDef="let b">
                  @if (b.isExpired) {
                    <mat-chip style="background-color:#f44336;color:white;">Expired</mat-chip>
                  } @else if (b.isExpiringSoon) {
                    <mat-chip style="background-color:#ff9800;color:white;">Expiring Soon</mat-chip>
                  } @else {
                    <mat-chip style="background-color:#4caf50;color:white;">OK</mat-chip>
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
    .filter-row { margin-bottom: 16px; }
    .loading, .empty-state {
      text-align: center; padding: 48px; color: rgba(0,0,0,.6);
      mat-icon { font-size: 64px; width: 64px; height: 64px; margin-bottom: 16px; }
    }
    table { width: 100%; }
    .expiring { color: #e65100; font-weight: 500; }
    .expired { color: #c62828; font-weight: 500; text-decoration: line-through; }
  `],
})
export default class StockBatchListComponent implements OnInit {
  batches = signal<StockBatchDto[]>([]);
  loading = signal(false);
  expiringOnly = false;
  displayedColumns = ['batchNumber', 'warehouse', 'quantity', 'unitCost', 'receivedDate', 'expiryDate', 'status'];

  constructor(private warehouseService: WarehouseService) {}

  ngOnInit() { this.loadBatches(); }

  loadBatches() {
    this.loading.set(true);
    this.warehouseService.listStockBatches({ expiringOnly: this.expiringOnly }).subscribe({
      next: (data) => { this.batches.set(data); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }
}
