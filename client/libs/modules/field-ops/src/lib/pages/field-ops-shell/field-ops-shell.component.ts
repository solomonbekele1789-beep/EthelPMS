import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTabsModule } from '@angular/material/tabs';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatTableModule } from '@angular/material/table';
import { MatChipsModule } from '@angular/material/chips';
import { TranslatePipe } from '@ngx-translate/core';
import { ConnectivityService, OfflineQueueService } from '@ethelpms/shared/core';

@Component({
  selector: 'ethelpms-field-ops-shell',
  standalone: true,
  imports: [
    CommonModule,
    MatTabsModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatTableModule,
    MatChipsModule,
    TranslatePipe,
  ],
  template: `
    <div class="field-ops-container">
      <h1>{{ 'fieldOps.title' | translate }}</h1>

      <!-- Connectivity Status Banner -->
      <mat-card class="status-banner" [class.offline]="!(isOnline$ | async)">
        <mat-card-content>
          <div class="status-content">
            <mat-icon>{{ (isOnline$ | async) ? 'cloud_done' : 'cloud_off' }}</mat-icon>
            <span>
              {{ (isOnline$ | async)
                ? ('fieldOps.onlineMode' | translate)
                : ('fieldOps.offlineMode' | translate) }}
            </span>
            @if (queuedItemsCount() > 0) {
              <mat-chip [style.background-color]="'#ff9800'" [style.color]="'white'">
                {{ queuedItemsCount() }} items queued
              </mat-chip>
            }
          </div>
        </mat-card-content>
      </mat-card>

      <!-- Tabs -->
      <mat-tab-group>
        <!-- Field Visits Tab -->
        <mat-tab [label]="'fieldOps.visits' | translate">
          <div class="tab-content">
            <div class="actions">
              <button mat-raised-button color="primary">
                <mat-icon>add</mat-icon>
                {{ 'fieldOps.newVisit' | translate }}
              </button>
            </div>
            <p class="placeholder">Field visits list will be displayed here.</p>
          </div>
        </mat-tab>

        <!-- Field Reports Tab -->
        <mat-tab [label]="'fieldOps.reports' | translate">
          <div class="tab-content">
            <div class="actions">
              <button mat-raised-button color="primary">
                <mat-icon>add</mat-icon>
                {{ 'fieldOps.newReport' | translate }}
              </button>
            </div>
            <p class="placeholder">Field reports list will be displayed here.</p>
          </div>
        </mat-tab>

        <!-- Sync Queue Tab -->
        <mat-tab>
          <ng-template mat-tab-label>
            <mat-icon class="tab-icon">sync</mat-icon>
            {{ 'fieldOps.syncQueue' | translate }}
            @if (queuedItemsCount() > 0) {
              <span class="badge">{{ queuedItemsCount() }}</span>
            }
          </ng-template>
          <div class="tab-content">
            <div class="actions">
              <button
                mat-raised-button
                color="primary"
                [disabled]="!(isOnline$ | async) || queuedItemsCount() === 0"
                (click)="syncNow()">
                <mat-icon>cloud_upload</mat-icon>
                {{ 'fieldOps.syncNow' | translate }}
              </button>
              <button
                mat-stroked-button
                color="warn"
                [disabled]="queuedItemsCount() === 0"
                (click)="clearQueue()">
                <mat-icon>delete</mat-icon>
                {{ 'fieldOps.clearQueue' | translate }}
              </button>
            </div>

            @if (queuedItemsCount() === 0) {
              <mat-card class="empty-state">
                <mat-card-content>
                  <mat-icon>check_circle</mat-icon>
                  <p>{{ 'fieldOps.noQueuedItems' | translate }}</p>
                </mat-card-content>
              </mat-card>
            } @else {
              <mat-card>
                <mat-card-content>
                  <p><strong>{{ queuedItemsCount() }}</strong> items waiting to sync</p>
                  <p class="hint">
                    {{ (isOnline$ | async)
                      ? 'Items will sync automatically when you click Sync Now'
                      : 'Items will sync automatically when connection is restored' }}
                  </p>
                </mat-card-content>
              </mat-card>
            }
          </div>
        </mat-tab>
      </mat-tab-group>
    </div>
  `,
  styles: [`
    .field-ops-container {
      padding: 24px;
    }

    h1 {
      margin: 0 0 24px 0;
      font-size: 24px;
      font-weight: 500;
    }

    .status-banner {
      margin-bottom: 24px;
      background-color: #e8f5e9;

      &.offline {
        background-color: #ffebee;
      }
    }

    .status-content {
      display: flex;
      align-items: center;
      gap: 12px;

      mat-icon {
        font-size: 32px;
        width: 32px;
        height: 32px;
      }

      span {
        font-size: 16px;
        font-weight: 500;
      }
    }

    .tab-content {
      padding: 24px 0;
    }

    .actions {
      display: flex;
      gap: 12px;
      margin-bottom: 24px;
    }

    .placeholder {
      color: rgba(0, 0, 0, 0.6);
      font-style: italic;
      padding: 48px;
      text-align: center;
      border: 2px dashed rgba(0, 0, 0, 0.12);
      border-radius: 8px;
    }

    .tab-icon {
      margin-right: 8px;
    }

    .badge {
      background-color: #f44336;
      color: white;
      border-radius: 12px;
      padding: 2px 8px;
      font-size: 12px;
      margin-left: 8px;
    }

    .empty-state {
      text-align: center;
      padding: 48px;

      mat-icon {
        font-size: 64px;
        width: 64px;
        height: 64px;
        color: #4caf50;
      }

      p {
        margin-top: 16px;
        font-size: 16px;
        color: rgba(0, 0, 0, 0.6);
      }
    }

    .hint {
      margin-top: 12px;
      font-size: 14px;
      color: rgba(0, 0, 0, 0.6);
    }
  `],
})
export class FieldOpsShellComponent implements OnInit {
  isOnline$!: ConnectivityService['online$'];
  queuedItemsCount = signal(0);

  constructor(
    private connectivityService: ConnectivityService,
    private offlineQueue: OfflineQueueService
  ) {
    this.isOnline$ = this.connectivityService.online$;
  }

  async ngOnInit() {
    await this.updateQueueCount();

    // Update count every 5 seconds
    setInterval(() => this.updateQueueCount(), 5000);
  }

  private async updateQueueCount() {
    const count = await this.offlineQueue.getQueuedCount();
    this.queuedItemsCount.set(count);
  }

  async syncNow() {
    const result = await this.offlineQueue.flush();
    alert(`Synced ${result.success} items successfully. ${result.failed} failed.`);
    await this.updateQueueCount();
  }

  async clearQueue() {
    if (confirm('Are you sure you want to clear all queued items? This cannot be undone.')) {
      await this.offlineQueue.clearQueue();
      await this.updateQueueCount();
    }
  }
}
