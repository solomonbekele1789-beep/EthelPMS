import { ChangeDetectionStrategy, Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatTabsModule } from '@angular/material/tabs';
import { TranslatePipe } from '@ngx-translate/core';
import { ContractService } from '../../services/contract.service';
import { ContractRecordDto } from '../../models/contract.model';

@Component({
  selector: 'ethelpms-contracts-list',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatCardModule,
    MatTabsModule,
    TranslatePipe,
  ],
  template: `
    <div class="page-container">
      <div class="header">
        <h2>{{ 'documents.contracts.title' | translate }}</h2>
        <button mat-raised-button color="primary" (click)="createContract()">
          <mat-icon>add</mat-icon>
          {{ 'documents.contracts.new' | translate }}
        </button>
      </div>

      <mat-tab-group>
        <!-- All Contracts -->
        <mat-tab [label]="'documents.contracts.all' | translate">
          <div class="tab-content">
            @if (loading()) {
              <div class="loading">{{ 'common.loading' | translate }}</div>
            } @else if (contracts().length === 0) {
              <div class="empty-state">
                <mat-icon>description</mat-icon>
                <p>{{ 'documents.contracts.noData' | translate }}</p>
              </div>
            } @else {
              <table mat-table [dataSource]="contracts()">
                <ng-container matColumnDef="number">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.number' | translate }}</th>
                  <td mat-cell *matCellDef="let c"><strong>{{ c.contractNumber }}</strong></td>
                </ng-container>

                <ng-container matColumnDef="title">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.title' | translate }}</th>
                  <td mat-cell *matCellDef="let c">{{ c.title }}</td>
                </ng-container>

                <ng-container matColumnDef="counterparty">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.counterparty' | translate }}</th>
                  <td mat-cell *matCellDef="let c">{{ c.counterpartyName }}</td>
                </ng-container>

                <ng-container matColumnDef="category">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.category' | translate }}</th>
                  <td mat-cell *matCellDef="let c">
                    <mat-chip>{{ c.contractCategory }}</mat-chip>
                  </td>
                </ng-container>

                <ng-container matColumnDef="endDate">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.endDate' | translate }}</th>
                  <td mat-cell *matCellDef="let c">
                    <span [class.expiring-soon]="c.daysUntilExpiry <= 30 && c.daysUntilExpiry > 0"
                          [class.expired]="c.daysUntilExpiry <= 0">
                      {{ c.endDate | date:'mediumDate' }}
                    </span>
                  </td>
                </ng-container>

                <ng-container matColumnDef="value">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.value' | translate }}</th>
                  <td mat-cell *matCellDef="let c">
                    @if (c.contractValue) {
                      {{ c.contractValue | number:'1.2-2' }} {{ c.currencyCode }}
                    } @else { - }
                  </td>
                </ng-container>

                <ng-container matColumnDef="daysLeft">
                  <th mat-header-cell *matHeaderCellDef>{{ 'documents.contracts.daysLeft' | translate }}</th>
                  <td mat-cell *matCellDef="let c">
                    @if (c.daysUntilExpiry > 0) {
                      <span [class.expiring-soon]="c.daysUntilExpiry <= 30">{{ c.daysUntilExpiry }} days</span>
                    } @else {
                      <span class="expired">Expired</span>
                    }
                  </td>
                </ng-container>

                <tr mat-header-row *matHeaderRowDef="displayedColumns"></tr>
                <tr mat-row *matRowDef="let row; columns: displayedColumns;"></tr>
              </table>
            }
          </div>
        </mat-tab>

        <!-- Expiring Contracts -->
        <mat-tab>
          <ng-template mat-tab-label>
            <mat-icon class="tab-icon">warning</mat-icon>
            {{ 'documents.contracts.expiring' | translate }}
            @if (expiringContracts().length > 0) {
              <span class="badge">{{ expiringContracts().length }}</span>
            }
          </ng-template>
          <div class="tab-content">
            @if (expiringLoading()) {
              <div class="loading">{{ 'common.loading' | translate }}</div>
            } @else if (expiringContracts().length === 0) {
              <div class="empty-state">
                <mat-icon>check_circle</mat-icon>
                <p>{{ 'documents.contracts.noExpiring' | translate }}</p>
              </div>
            } @else {
              <div class="expiring-banner">
                <mat-icon>warning</mat-icon>
                {{ expiringContracts().length }} contracts expiring within 30 days
              </div>
              <table mat-table [dataSource]="expiringContracts()">
                <ng-container matColumnDef="number">
                  <th mat-header-cell *matHeaderCellDef>Contract #</th>
                  <td mat-cell *matCellDef="let c"><strong>{{ c.contractNumber }}</strong></td>
                </ng-container>
                <ng-container matColumnDef="title">
                  <th mat-header-cell *matHeaderCellDef>Title</th>
                  <td mat-cell *matCellDef="let c">{{ c.title }}</td>
                </ng-container>
                <ng-container matColumnDef="counterparty">
                  <th mat-header-cell *matHeaderCellDef>Counterparty</th>
                  <td mat-cell *matCellDef="let c">{{ c.counterpartyName }}</td>
                </ng-container>
                <ng-container matColumnDef="endDate">
                  <th mat-header-cell *matHeaderCellDef>End Date</th>
                  <td mat-cell *matCellDef="let c" class="expiring-soon">{{ c.endDate | date:'mediumDate' }}</td>
                </ng-container>
                <ng-container matColumnDef="daysLeft">
                  <th mat-header-cell *matHeaderCellDef>Days Left</th>
                  <td mat-cell *matCellDef="let c" class="expiring-soon"><strong>{{ c.daysUntilExpiry }}</strong></td>
                </ng-container>
                <tr mat-header-row *matHeaderRowDef="['number','title','counterparty','endDate','daysLeft']"></tr>
                <tr mat-row *matRowDef="let row; columns: ['number','title','counterparty','endDate','daysLeft'];"></tr>
              </table>
            }
          </div>
        </mat-tab>
      </mat-tab-group>
    </div>
  `,
  styles: [`
    .page-container { padding: 24px; }
    .header {
      display: flex; justify-content: space-between; align-items: center; margin-bottom: 24px;
      h2 { margin: 0; font-size: 24px; font-weight: 500; }
    }
    .tab-content { padding-top: 24px; }
    .loading, .empty-state {
      text-align: center; padding: 48px; color: rgba(0,0,0,.6);
      mat-icon { font-size: 64px; width: 64px; height: 64px; margin-bottom: 16px; }
    }
    table { width: 100%; }
    .expiring-soon { color: #e65100; font-weight: 500; }
    .expired { color: #c62828; font-weight: 500; }
    .tab-icon { margin-right: 8px; vertical-align: middle; }
    .badge {
      background-color: #f44336; color: white; border-radius: 12px;
      padding: 2px 8px; font-size: 12px; margin-left: 8px;
    }
    .expiring-banner {
      display: flex; align-items: center; gap: 8px;
      background: #fff3e0; padding: 12px 16px; border-radius: 8px;
      margin-bottom: 16px; color: #e65100; font-weight: 500;
    }
  `],
})
export default class ContractsListComponent implements OnInit {
  contracts = signal<ContractRecordDto[]>([]);
  expiringContracts = signal<ContractRecordDto[]>([]);
  loading = signal(false);
  expiringLoading = signal(false);
  displayedColumns = ['number', 'title', 'counterparty', 'category', 'endDate', 'value', 'daysLeft'];

  constructor(private contractService: ContractService) {}

  ngOnInit() {
    this.loadContracts();
    this.loadExpiringContracts();
  }

  loadContracts() {
    this.loading.set(true);
    this.contractService.listContracts().subscribe({
      next: (data) => { this.contracts.set(data); this.loading.set(false); },
      error: () => this.loading.set(false),
    });
  }

  loadExpiringContracts() {
    this.expiringLoading.set(true);
    this.contractService.getExpiringContracts(30).subscribe({
      next: (data) => { this.expiringContracts.set(data); this.expiringLoading.set(false); },
      error: () => this.expiringLoading.set(false),
    });
  }

  createContract() {
    // TODO: open create contract dialog
    console.log('create contract');
  }
}
