import { Injectable, inject } from '@angular/core';
import { Observable, forkJoin, catchError, of, map } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';

export interface DashboardSummary {
  activeProjects: number;
  totalUsers: number;
  pendingTasks: number;
  unreadNotifications: number;
  openRisks: number;
  recentActivities: RecentActivityDto[];
}

export interface RecentActivityDto {
  id: string;
  description: string;
  module: string;
  createdAt: string;
  actorName?: string;
}

export interface DashboardKpiDto {
  activeProjects: number;
  pendingTasks: number;
  openRisks: number;
  unreadNotifications: number;
  totalBeneficiaries: number;
  totalUsers: number;
}

@Injectable({ providedIn: 'root' })
export class DashboardService {
  private readonly api = inject(ApiService);

  getSummary(): Observable<DashboardKpiDto> {
    return this.api.get<DashboardKpiDto>('/dashboard/summary');
  }

  getRecentActivity(): Observable<RecentActivityDto[]> {
    return this.api.get<RecentActivityDto[]>('/dashboard/recent-activity');
  }

  /**
   * Compose a full dashboard view from multiple lightweight KPI endpoints.
   * Each call is wrapped with catchError so a single module outage doesn't
   * blank the whole dashboard.
   */
  getDashboardData(): Observable<{
    kpi: DashboardKpiDto;
    activities: RecentActivityDto[];
  }> {
    return forkJoin({
      kpi: this.getSummary().pipe(
        catchError(() => of<DashboardKpiDto>({
          activeProjects: 0,
          pendingTasks: 0,
          openRisks: 0,
          unreadNotifications: 0,
          totalBeneficiaries: 0,
          totalUsers: 0,
        }))
      ),
      activities: this.getRecentActivity().pipe(
        catchError(() => of<RecentActivityDto[]>([]))
      ),
    });
  }
}
