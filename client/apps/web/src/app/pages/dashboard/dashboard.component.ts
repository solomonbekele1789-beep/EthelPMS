import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Store } from '@ngrx/store';
import { TranslatePipe } from '@ngx-translate/core';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatDividerModule } from '@angular/material/divider';

import { selectCurrentUser } from '@ethelpms/shared/core';
import { DashboardService, DashboardKpiDto, RecentActivityDto } from './dashboard.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    RouterLink,
    TranslatePipe,
    DatePipe,
    MatCardModule,
    MatButtonModule,
    MatIconModule,
    MatProgressBarModule,
    MatDividerModule,
  ],
  template: `
    <div class="dashboard">

      <!-- Welcome header -->
      <div class="dashboard__header">
        @if (user(); as u) {
          <h1 class="dashboard__welcome">
            {{ 'dashboard.welcome' | translate: { name: u.firstName } }}
          </h1>
        } @else {
          <h1 class="dashboard__welcome">{{ 'dashboard.title' | translate }}</h1>
        }
        <p class="dashboard__date">{{ today | date:'fullDate' }}</p>
      </div>

      <!-- Loading state -->
      @if (loading()) {
        <mat-progress-bar mode="indeterminate" class="dashboard__loader" />
      }

      <!-- Error banner -->
      @if (loadError()) {
        <div class="dashboard__error" role="alert">
          <mat-icon>error_outline</mat-icon>
          Unable to load dashboard data. Some figures may be unavailable.
        </div>
      }

      <!-- KPI cards -->
      <div class="dashboard__kpi-grid">
        @for (card of kpiCards; track card.valueKey) {
          <a [routerLink]="card.link" class="kpi-card" [style.--kpi-color]="card.color">
            <div class="kpi-card__icon">
              <mat-icon>{{ card.icon }}</mat-icon>
            </div>
            <div class="kpi-card__body">
              <span class="kpi-card__value">
                @if (loading()) { — } @else { {{ kpi()[card.valueKey] ?? 0 | number }} }
              </span>
              <span class="kpi-card__label">{{ card.labelKey | translate }}</span>
            </div>
            <mat-icon class="kpi-card__arrow">arrow_forward</mat-icon>
          </a>
        }
      </div>

      <!-- Bottom row: Recent Activity -->
      <div class="dashboard__bottom">

        <mat-card class="dashboard__activity">
          <mat-card-header>
            <mat-card-title>
              <mat-icon>history</mat-icon>
              Recent Activity
            </mat-card-title>
            <span class="spacer"></span>
          </mat-card-header>
          <mat-card-content>
            @if (loading()) {
              @for (i of [1,2,3,4,5]; track i) {
                <div class="activity-skeleton"></div>
              }
            } @else if (activities().length === 0) {
              <div class="empty-activity">
                <mat-icon>inbox</mat-icon>
                <p>No recent activity to display</p>
              </div>
            } @else {
              @for (item of activities(); track item.id) {
                <div class="activity-item">
                  <div class="activity-item__dot"></div>
                  <div class="activity-item__body">
                    <div class="activity-item__desc">{{ item.description }}</div>
                    <div class="activity-item__meta">
                      <span class="activity-item__module">{{ item.module }}</span>
                      @if (item.actorName) {
                        <span>·</span>
                        <span>{{ item.actorName }}</span>
                      }
                      <span>·</span>
                      <span>{{ item.createdAt | date:'mediumDateTime' }}</span>
                    </div>
                  </div>
                </div>
              }
            }
          </mat-card-content>
        </mat-card>

        <!-- Quick Links -->
        <mat-card class="dashboard__quicklinks">
          <mat-card-header>
            <mat-card-title>
              <mat-icon>bolt</mat-icon>
              Quick Links
            </mat-card-title>
          </mat-card-header>
          <mat-card-content>
            <nav class="quicklinks-nav">
              @for (link of quickLinks; track link.path) {
                <a [routerLink]="link.path" class="quicklink">
                  <mat-icon [style.color]="link.color">{{ link.icon }}</mat-icon>
                  <span>{{ link.label }}</span>
                  <mat-icon class="quicklink__arrow">chevron_right</mat-icon>
                </a>
              }
            </nav>
          </mat-card-content>
        </mat-card>

      </div>
    </div>
  `,
  styles: [`
    .dashboard {
      max-width: 1400px;
    }

    // ── Header ───────────────────────────────────────────────────────────
    .dashboard__header {
      margin-bottom: 1.5rem;
      display: flex;
      align-items: baseline;
      justify-content: space-between;
      flex-wrap: wrap;
      gap: 0.5rem;
    }

    .dashboard__welcome {
      font-size: 1.5rem;
      font-weight: 700;
      color: var(--text-primary, #111827);
      margin: 0;
    }

    .dashboard__date {
      font-size: 0.875rem;
      color: var(--text-secondary, #6b7280);
      margin: 0;
    }

    .dashboard__loader {
      margin-bottom: 1rem;
    }

    .dashboard__error {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.75rem 1rem;
      background: rgba(239, 68, 68, 0.08);
      border: 1px solid rgba(239, 68, 68, 0.3);
      border-radius: 8px;
      color: #b91c1c;
      font-size: 0.875rem;
      margin-bottom: 1.25rem;

      mat-icon { font-size: 20px; width: 20px; height: 20px; }
    }

    // ── KPI grid ─────────────────────────────────────────────────────────
    .dashboard__kpi-grid {
      display: grid;
      grid-template-columns: repeat(auto-fill, minmax(200px, 1fr));
      gap: 1rem;
      margin-bottom: 1.5rem;
    }

    .kpi-card {
      display: flex;
      align-items: center;
      gap: 1rem;
      padding: 1.125rem 1.25rem;
      background: var(--bg-primary, #ffffff);
      border-radius: 12px;
      border: 1px solid var(--border-color, #e5e7eb);
      text-decoration: none;
      color: inherit;
      transition: box-shadow 0.2s, transform 0.2s;
      position: relative;
      overflow: hidden;

      &::before {
        content: '';
        position: absolute;
        left: 0;
        top: 0;
        bottom: 0;
        width: 4px;
        background: var(--kpi-color, #2563eb);
        border-radius: 4px 0 0 4px;
      }

      &:hover {
        box-shadow: 0 4px 16px rgba(0,0,0,0.08);
        transform: translateY(-2px);
      }
    }

    .kpi-card__icon {
      display: flex;
      align-items: center;
      justify-content: center;
      width: 44px;
      height: 44px;
      border-radius: 10px;
      background: color-mix(in srgb, var(--kpi-color, #2563eb) 12%, transparent);
      color: var(--kpi-color, #2563eb);
      flex-shrink: 0;

      mat-icon { font-size: 22px; width: 22px; height: 22px; }
    }

    .kpi-card__body {
      flex: 1;
      display: flex;
      flex-direction: column;
      min-width: 0;
    }

    .kpi-card__value {
      font-size: 1.75rem;
      font-weight: 700;
      color: var(--text-primary, #111827);
      line-height: 1;
      margin-bottom: 4px;
    }

    .kpi-card__label {
      font-size: 0.75rem;
      color: var(--text-secondary, #6b7280);
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .kpi-card__arrow {
      color: var(--text-secondary, #9ca3af);
      font-size: 18px;
      width: 18px;
      height: 18px;
      flex-shrink: 0;
    }

    // ── Bottom row ───────────────────────────────────────────────────────
    .dashboard__bottom {
      display: grid;
      grid-template-columns: 1fr 320px;
      gap: 1rem;

      @media (max-width: 1024px) {
        grid-template-columns: 1fr;
      }
    }

    // ── Activity ─────────────────────────────────────────────────────────
    .dashboard__activity {
      mat-card-header {
        mat-card-title {
          display: flex;
          align-items: center;
          gap: 0.5rem;
          font-size: 1rem;
          mat-icon { font-size: 20px; width: 20px; height: 20px; color: #6b7280; }
        }
      }

      .spacer { flex: 1; }
    }

    .activity-skeleton {
      height: 44px;
      background: linear-gradient(90deg, #f3f4f6 25%, #e5e7eb 50%, #f3f4f6 75%);
      background-size: 200% 100%;
      animation: shimmer 1.5s infinite;
      border-radius: 6px;
      margin-bottom: 8px;
    }

    @keyframes shimmer {
      0% { background-position: 200% 0; }
      100% { background-position: -200% 0; }
    }

    .empty-activity {
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      padding: 2rem;
      color: var(--text-secondary, #9ca3af);
      text-align: center;
      mat-icon { font-size: 40px; width: 40px; height: 40px; margin-bottom: 0.5rem; }
      p { margin: 0; font-size: 0.875rem; }
    }

    .activity-item {
      display: flex;
      gap: 0.75rem;
      padding: 0.625rem 0;
      border-bottom: 1px solid var(--border-color, #f3f4f6);

      &:last-child { border-bottom: none; }
    }

    .activity-item__dot {
      width: 8px;
      height: 8px;
      border-radius: 50%;
      background: #2563eb;
      margin-top: 6px;
      flex-shrink: 0;
    }

    .activity-item__body { flex: 1; min-width: 0; }

    .activity-item__desc {
      font-size: 0.875rem;
      color: var(--text-primary, #374151);
      margin-bottom: 2px;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .activity-item__meta {
      display: flex;
      align-items: center;
      gap: 0.375rem;
      font-size: 0.75rem;
      color: var(--text-secondary, #9ca3af);
      flex-wrap: wrap;
    }

    .activity-item__module {
      background: rgba(37, 99, 235, 0.08);
      color: #2563eb;
      padding: 1px 6px;
      border-radius: 4px;
      font-weight: 500;
    }

    // ── Quick Links ──────────────────────────────────────────────────────
    .dashboard__quicklinks {
      mat-card-header mat-card-title {
        display: flex;
        align-items: center;
        gap: 0.5rem;
        font-size: 1rem;
        mat-icon { font-size: 20px; width: 20px; height: 20px; color: #6b7280; }
      }
    }

    .quicklinks-nav {
      display: flex;
      flex-direction: column;
      gap: 2px;
    }

    .quicklink {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.625rem 0.5rem;
      border-radius: 8px;
      text-decoration: none;
      color: var(--text-primary, #374151);
      font-size: 0.875rem;
      font-weight: 500;
      transition: background 0.15s;

      mat-icon:first-child { font-size: 20px; width: 20px; height: 20px; }

      &:hover { background: var(--bg-secondary, #f3f4f6); }
    }

    .quicklink__arrow {
      margin-left: auto;
      font-size: 18px;
      width: 18px;
      height: 18px;
      color: var(--text-secondary, #9ca3af);
    }
  `]
})
export default class DashboardComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly dashboardService = inject(DashboardService);

  readonly user = this.store.selectSignal(selectCurrentUser);

  readonly loading = signal(true);
  readonly loadError = signal(false);
  readonly kpi = signal<DashboardKpiDto>({
    activeProjects: 0,
    pendingTasks: 0,
    openRisks: 0,
    unreadNotifications: 0,
    totalBeneficiaries: 0,
    totalUsers: 0,
  });
  readonly activities = signal<RecentActivityDto[]>([]);

  readonly today = new Date();

  readonly kpiCards: Array<{ labelKey: string; icon: string; color: string; link: string; valueKey: keyof DashboardKpiDto }> = [
    { labelKey: 'nav.projects', icon: 'folder_open', color: '#2563eb', link: '/projects', valueKey: 'activeProjects' },
    { labelKey: 'nav.users', icon: 'people', color: '#7c3aed', link: '/users', valueKey: 'totalUsers' },
    { labelKey: 'nav.tasks', icon: 'task_alt', color: '#059669', link: '/tasks', valueKey: 'pendingTasks' },
    { labelKey: 'nav.participants', icon: 'groups', color: '#d97706', link: '/participants', valueKey: 'totalBeneficiaries' },
    { labelKey: 'nav.risk', icon: 'warning', color: '#dc2626', link: '/risk', valueKey: 'openRisks' },
    { labelKey: 'nav.notifications', icon: 'notifications', color: '#0891b2', link: '/notifications', valueKey: 'unreadNotifications' },
  ];

  readonly quickLinks = [
    { path: '/projects', label: 'New Project', icon: 'add_circle', color: '#2563eb' },
    { path: '/tasks', label: 'My Tasks', icon: 'task_alt', color: '#059669' },
    { path: '/procurement', label: 'Procurement Requests', icon: 'shopping_cart', color: '#d97706' },
    { path: '/documents', label: 'Document Library', icon: 'description', color: '#7c3aed' },
    { path: '/reporting', label: 'Reports', icon: 'assessment', color: '#0891b2' },
    { path: '/profile', label: 'My Account', icon: 'manage_accounts', color: '#6b7280' },
  ];

  ngOnInit(): void {
    this.dashboardService.getDashboardData().subscribe({
      next: ({ kpi, activities }) => {
        this.kpi.set(kpi);
        this.activities.set(activities);
        this.loading.set(false);
      },
      error: () => {
        this.loadError.set(true);
        this.loading.set(false);
      },
    });
  }
}
