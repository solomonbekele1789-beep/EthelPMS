import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatListModule } from '@angular/material/list';
import { TranslatePipe } from '@ngx-translate/core';
import { StrategicPlanService } from '../../services/strategic-plan.service';
import { StrategicPlan } from '../../models/strategic-plan.model';

@Component({
  selector: 'ethelpms-strategic-plans',
  standalone: true,
  imports: [
    CommonModule,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatExpansionModule,
    MatListModule,
    TranslatePipe,
  ],
  template: `
    <div class="strategic-plans-container">
      <div class="header">
        <div>
          <h2>{{ 'planning.strategicPlans.title' | translate }}</h2>
          <p class="subtitle">{{ 'planning.strategicPlans.subtitle' | translate }}</p>
        </div>
        <button mat-raised-button color="primary" (click)="createPlan()">
          <mat-icon>add</mat-icon>
          {{ 'planning.strategicPlans.new' | translate }}
        </button>
      </div>

      @if (loading()) {
        <mat-card>
          <mat-progress-bar mode="indeterminate"></mat-progress-bar>
        </mat-card>
      } @else if (plans().length === 0) {
        <mat-card>
          <mat-card-content>
            <div class="empty-state">
              <mat-icon>description</mat-icon>
              <p>{{ 'planning.strategicPlans.noData' | translate }}</p>
            </div>
          </mat-card-content>
        </mat-card>
      } @else {
        @for (plan of plans(); track plan.id) {
          <mat-card class="plan-card">
            <mat-card-header>
              <mat-card-title>{{ plan.title }}</mat-card-title>
              <mat-card-subtitle>{{ plan.startYear }} - {{ plan.endYear }} ({{ plan.endYear - plan.startYear }} years)</mat-card-subtitle>
            </mat-card-header>
            <mat-card-content>
              @if (plan.vision) {
                <div class="plan-section">
                  <h3>{{ 'planning.strategicPlans.vision' | translate }}</h3>
                  <p>{{ plan.vision }}</p>
                </div>
              }
              @if (plan.mission) {
                <div class="plan-section">
                  <h3>{{ 'planning.strategicPlans.mission' | translate }}</h3>
                  <p>{{ plan.mission }}</p>
                </div>
              }

              <div class="objectives-section">
                <h3>{{ 'planning.strategicPlans.objectives' | translate }} ({{ plan.objectives.length }})</h3>
                @if (plan.objectives.length > 0) {
                  <mat-accordion>
                    @for (objective of plan.objectives; track objective.id) {
                      <mat-expansion-panel>
                        <mat-expansion-panel-header>
                          <mat-panel-title>
                            <strong>{{ objective.code }}</strong>: {{ objective.title }}
                          </mat-panel-title>
                          @if (objective.currentValue !== undefined && objective.targetValue !== undefined) {
                            <mat-panel-description>
                              {{ objective.currentValue }} / {{ objective.targetValue }} {{ objective.targetKpi }}
                            </mat-panel-description>
                          }
                        </mat-expansion-panel-header>

                        @if (objective.description) {
                          <p class="objective-description">{{ objective.description }}</p>
                        }

                        <div class="objective-details">
                          @if (objective.targetKpi) {
                            <div class="detail-row">
                              <span class="label">{{ 'planning.strategicPlans.kpi' | translate }}:</span>
                              <span class="value">{{ objective.targetKpi }}</span>
                            </div>
                          }
                          @if (objective.baselineValue !== undefined) {
                            <div class="detail-row">
                              <span class="label">{{ 'planning.strategicPlans.baseline' | translate }}:</span>
                              <span class="value">{{ objective.baselineValue }}</span>
                            </div>
                          }
                          @if (objective.targetValue !== undefined) {
                            <div class="detail-row">
                              <span class="label">{{ 'planning.strategicPlans.target' | translate }}:</span>
                              <span class="value">{{ objective.targetValue }}</span>
                            </div>
                          }
                          @if (objective.currentValue !== undefined) {
                            <div class="detail-row">
                              <span class="label">{{ 'planning.strategicPlans.current' | translate }}:</span>
                              <span class="value">{{ objective.currentValue }}</span>
                            </div>
                            @if (objective.targetValue) {
                              <mat-progress-bar
                                mode="determinate"
                                [value]="(objective.currentValue / objective.targetValue) * 100"
                                class="objective-progress">
                              </mat-progress-bar>
                            }
                          }
                          @if (objective.programmeName) {
                            <div class="detail-row">
                              <span class="label">{{ 'planning.strategicPlans.programme' | translate }}:</span>
                              <span class="value">{{ objective.programmeName }}</span>
                            </div>
                          }
                        </div>
                      </mat-expansion-panel>
                    }
                  </mat-accordion>
                } @else {
                  <p class="no-objectives">{{ 'planning.strategicPlans.noObjectives' | translate }}</p>
                }
              </div>
            </mat-card-content>
            <mat-card-actions>
              <button mat-button (click)="editPlan(plan)">
                <mat-icon>edit</mat-icon>
                {{ 'common.edit' | translate }}
              </button>
              <button mat-button (click)="addObjective(plan)">
                <mat-icon>add_circle</mat-icon>
                {{ 'planning.strategicPlans.addObjective' | translate }}
              </button>
            </mat-card-actions>
          </mat-card>
        }
      }
    </div>
  `,
  styles: [`
    .strategic-plans-container {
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

    .plan-card {
      margin-bottom: 24px;
    }

    .plan-section {
      margin-bottom: 24px;

      h3 {
        margin: 0 0 8px 0;
        font-size: 16px;
        font-weight: 500;
        color: #1976d2;
      }

      p {
        margin: 0;
        color: rgba(0, 0, 0, 0.87);
        line-height: 1.6;
      }
    }

    .objectives-section {
      margin-top: 24px;

      h3 {
        margin: 0 0 16px 0;
        font-size: 16px;
        font-weight: 500;
      }

      .no-objectives {
        color: rgba(0, 0, 0, 0.6);
        font-style: italic;
      }
    }

    .objective-description {
      margin: 0 0 16px 0;
      padding: 12px;
      background-color: #f5f5f5;
      border-radius: 4px;
      font-style: italic;
    }

    .objective-details {
      .detail-row {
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

    .objective-progress {
      margin-top: 8px;
      margin-bottom: 12px;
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
export class StrategicPlansComponent implements OnInit {
  plans = signal<StrategicPlan[]>([]);
  loading = signal(false);

  constructor(private strategicPlanService: StrategicPlanService) {}

  ngOnInit() {
    this.loadPlans();
  }

  loadPlans() {
    this.loading.set(true);
    this.strategicPlanService.getStrategicPlans().subscribe({
      next: (data) => {
        this.plans.set(data);
        this.loading.set(false);
      },
      error: () => this.loading.set(false)
    });
  }

  createPlan() {
    // TODO: Open create strategic plan dialog
    console.log('Create strategic plan');
  }

  editPlan(plan: StrategicPlan) {
    // TODO: Open edit strategic plan dialog
    console.log('Edit strategic plan', plan);
  }

  addObjective(plan: StrategicPlan) {
    // TODO: Open add objective dialog
    console.log('Add objective to plan', plan);
  }
}
