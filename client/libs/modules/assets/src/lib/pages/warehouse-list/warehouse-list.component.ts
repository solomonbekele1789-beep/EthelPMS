import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { TranslatePipe } from '@ngx-translate/core';
import { WarehouseService } from '../../services/warehouse.service';
import { WarehouseDto } from '../../models/warehouse.model';

@Component({
  selector: 'ethelpms-warehouse-list',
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
    MatSlideToggleModule,
    TranslatePipe,
  ],
  template: `
    <div class="page-container">
      <div class="header">
        <h2>{{ 'assets.warehouses.title' | translate }}</h2>
        <button mat-raised-button color="primary" (click)="createWarehouse()">
          <mat-icon>add</mat-icon>
          {{ 'assets.warehouses.new' | translate }}
        </button>
      </div>

      <mat-card>
        <mat-card-content>
          <div class="filter-row">
            <mat-slide-toggle [(ngModel)]="activeOnly" (change)="loadWarehouses()">
              {{ 'assets.warehouses.activeOnly' | translate }}
            </mat-slide-toggle>
          </div>

          @if (loading()) {
            <div class="loading">{{ 'common.loading' | translate }}</div>
          } @else if (warehouses().length === 0) {
            <div class="empty-state">
              <mat-icon>warehouse</mat-icon>
              <p>{{ 'assets.warehouses.noData' | translate }}</p>
            </div>
          } @else {
            <table mat-table [dataSource]="warehouses()">
              <ng-container matColumnDef="code">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.warehouses.code' | translate }}</th>
                <td mat-cell *matCellDef="let w"><strong>{{ w.code }}</strong></td>
              </ng-container>

              <ng-container matColumnDef="name">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.warehouses.name' | translate }}</th>
                <td mat-cell *matCellDef="let w">{{ w.name }}</td>
              </ng-container>

              <ng-container matColumnDef="location">
                <th mat-header-cell *matHeaderCellDef>{{ 'assets.warehouses.location' | translate }}</th>
                <td mat-cell *matCellDef="let w">{{ w.locationAddress || '-' }}</td>
              </ng-container>

              <ng-container matColumnDef="status">
                <th mat-header-cell *matHeaderCellDef>{{ 'common.status' | translate }}</th>
                <td mat-cell *matCellDef="let w">
                  <mat-chip [style.background-color]="w.isActive ? '#4caf50' : '#9e9e9e'" [style.color]="'white'">
                    {{ w.isActive ? ('common.active' | translate) : ('common.inactive' | translate) }}
                  </mat-chip>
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
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 24px;
      h2 { margin: 0; font-size: 24px; font-weight: 500; }
    }
    .filter-row { margin-bottom: 16px; }
    .loading, .empty-state {
      text-align: center;
      padding: 48px;
      color: rgba(0,0,0,.6);
      mat-icon { font-size: 64px; width: 64px; height: 64px; margin-bottom: 16px; }
    }
    table { width: 100%; }
  `],
})
export default class WarehouseListComponent implements OnInit {
  warehouses = signal<WarehouseDto[]>([]);
  loading = signal(false);
  activeOnly = false;
  displayedColumns = ['code', 'name', 'location', 'status'];

  constructor(private warehouseService: WarehouseService) {}

  ngOnInit() {
    this.loadWarehouses();
  }

  loadWarehouses() {
    this.loading.set(true);
    this.warehouseService.listWarehouses(this.activeOnly).subscribe({
      next: (data) => { this.warehouses.set(data); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  createWarehouse() {
    // TODO: open create warehouse dialog
    console.log('create warehouse');
  }
}
