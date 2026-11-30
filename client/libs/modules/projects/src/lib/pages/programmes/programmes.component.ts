import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatCardModule } from '@angular/material/card';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { TranslatePipe } from '@ngx-translate/core';
import { ProgrammeService } from '../../services/programme.service';
import { Programme } from '../../models/programme.model';

@Component({
  selector: 'ethelpms-programmes',
  standalone: true,
  imports: [
    CommonModule,
    MatTableModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatCardModule,
    MatProgressBarModule,
    TranslatePipe,
  ],
  template: `
    <div class="programmes-container">
      <div class="header">
        <div>
          <h2>{{ 'projects.programmes.title' | translate }}</h2>
          <p class="subtitle">{{ 'projects.programmes.subtitle' | translate }}</p>
        </div>
        <button mat-raised-button color="primary" (click)="createProgramme()">
          <mat-icon>add</mat-icon>
          {{ 'projects.programmes.new' | translate }}
        </button>
      </div>

      @if (loading()) {
        <mat-card>
          <mat-progress-bar mode="indeterminate"></mat-progress-bar>
        </mat-card>
      } @else if (programmes().length === 0) {
        <mat-card>
          <mat-card-content>
            <div class="empty-state">
              <mat-icon>folder_special</mat-icon>
              <p>{{ 'projects.programmes.noData' | translate }}</p>
            </div>
          </mat-card-content>
        </mat-card>
      } @else {
        <div class="programmes-grid">
          @for (programme of programmes(); track programme.id) {
            <mat-card class="programme-card">
              <mat-card-header>
                <mat-card-title>{{ programme.name }}</mat-card-title>
                <mat-card-subtitle>{{ programme.code }} | {{ programme.sector }}</mat-card-subtitle>
              </mat-card-header>
              <mat-card-content>
                <div class="programme-info">
                  <div class="info-row">
                    <span class="label">{{ 'projects.programmes.period' | translate }}:</span>
                    <span class="value">
                      {{ programme.startDate | date:'shortDate' }} -
                      {{ programme.endDate ? (programme.endDate | date:'shortDate') : 'Ongoing' }}
                    </span>
                  </div>
                  <div class="info-row">
                    <span class="label">{{ 'projects.programmes.budget' | translate }}:</span>
                    <span class="value">{{ programme.totalBudgetTarget | currency:programme.currencyCode:'symbol':'1.0-0' }}</span>
                  </div>
                  @if (programme.actualSpent !== undefined) {
                    <div class="info-row">
                      <span class="label">{{ 'projects.programmes.spent' | translate }}:</span>
                      <span class="value">{{ programme.actualSpent | currency:programme.currencyCode:'symbol':'1.0-0' }}</span>
                    </div>
                    <div class="budget-progress">
                      <mat-progress-bar
                        mode="determinate"
                        [value]="(programme.actualSpent / programme.totalBudgetTarget) * 100">
                      </mat-progress-bar>
                      <span class="progress-text">
                        {{ ((programme.actualSpent / programme.totalBudgetTarget) * 100) | number:'1.0-0' }}%
                      </span>
                    </div>
                  }
                  <div class="info-row">
                    <span class="label">{{ 'projects.programmes.projects' | translate }}:</span>
                    <span class="value">{{ programme.projectsCount || 0 }} projects</span>
                  </div>
                  @if (programme.programmeManagerName) {
                    <div class="info-row">
                      <span class="label">{{ 'projects.programmes.manager' | translate }}:</span>
                      <span class="value">{{ programme.programmeManagerName }}</span>
                    </div>
                  }
                </div>
                <div class="programme-status">
                  <mat-chip [style.background-color]="getStatusColor(programme.status)">
                    {{ programme.status }}
                  </mat-chip>
                </div>
              </mat-card-content>
              <mat-card-actions>
                <button mat-button (click)="viewProgramme(programme)">
                  <mat-icon>visibility</mat-icon>
                  {{ 'common.view' | translate }}
                </button>
                <button mat-button (click)="editProgramme(programme)">
                  <mat-icon>edit</mat-icon>
                  {{ 'common.edit' | translate }}
                </button>
              </mat-card-actions>
            </mat-card>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    .programmes-container {
      padding: 24px;
    }

    .header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      margin-bottom: 24px;

      h2 {
        margin: 0 0 4px 0;
        font-size: 24px;
        font-weight: 500;
      }

      .subtitle {
        margin: 0;
        color: rgba(0, 0, 0, 0.6);
        font-size: 14px;
      }
    }

    .programmes-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(400px, 1fr));
      gap: 24px;
    }

    .programme-card {
      display: flex;
      flex-direction: column;
    }

    .programme-info {
      margin: 16px 0;

      .info-row {
        display: flex;
        justify-content: space-between;
        margin-bottom: 12px;

        .label {
          font-weight: 500;
          color: rgba(0, 0, 0, 0.6);
        }

        .value {
          font-weight: 500;
        }
      }
    }

    .budget-progress {
      margin-top: 8px;
      position: relative;

      .progress-text {
        position: absolute;
        top: 50%;
        left: 50%;
        transform: translate(-50%, -50%);
        font-size: 12px;
        font-weight: 600;
        color: white;
        text-shadow: 0 0 3px rgba(0, 0, 0, 0.5);
      }
    }

    .programme-status {
      margin-top: 12px;

      mat-chip {
        color: white;
        font-weight: 500;
      }
    }

    .empty-state {
      text-align: center;
      padding: 48px;
      color: rgba(0, 0, 0, 0.6);

      mat-icon {
        font-size: 64px;
        width: 64px;
        height: 64px;
        margin-bottom: 16px;
        opacity: 0.5;
      }

      p {
        font-size: 16px;
      }
    }
  `],
})
export class ProgrammesComponent implements OnInit {
  programmes = signal<Programme[]>([]);
  loading = signal(false);

  constructor(private programmeService: ProgrammeService) {}

  ngOnInit() {
    this.loadProgrammes();
  }

  loadProgrammes() {
    this.loading.set(true);
    this.programmeService.getProgrammes().subscribe({
      next: (data) => {
        this.programmes.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  createProgramme() {
    // TODO: Open create programme dialog
    console.log('Create programme');
  }

  viewProgramme(programme: Programme) {
    // TODO: Navigate to programme detail
    console.log('View programme', programme);
  }

  editProgramme(programme: Programme) {
    // TODO: Open edit programme dialog
    console.log('Edit programme', programme);
  }

  getStatusColor(status: string): string {
    const colors: Record<string, string> = {
      'Draft': '#9e9e9e',
      'Approved': '#4caf50',
      'Rejected': '#f44336'
    };
    return colors[status] || '#9e9e9e';
  }
}
