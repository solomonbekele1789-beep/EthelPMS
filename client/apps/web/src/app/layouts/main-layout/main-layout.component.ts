import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  OnDestroy,
  inject,
  signal,
  computed,
} from '@angular/core';
import { RouterOutlet, RouterLink, RouterLinkActive, Router, NavigationEnd } from '@angular/router';
import { CommonModule } from '@angular/common';
import { Store } from '@ngrx/store';
import { TranslatePipe } from '@ngx-translate/core';
import { MatBadgeModule } from '@angular/material/badge';
import { MatMenuModule } from '@angular/material/menu';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { MatDividerModule } from '@angular/material/divider';
import { Subscription, filter, interval, startWith } from 'rxjs';

import {
  AuthActions,
  selectCurrentUser,
  selectIsAuthenticated,
  selectUiSidebarCollapsed,
  selectGlobalLoading,
  UiActions,
  PermissionService,
} from '@ethelpms/shared/core';
import {
  BreadcrumbNavComponent,
  LanguageToggleComponent,
  ThemeToggleComponent,
  AvatarInitialsComponent,
} from '@ethelpms/shared/ui';
import { NotificationService } from '@ethelpms/modules/notifications';
import { environment } from '../../../environments/environment';

interface NavItem {
  path: string;
  labelKey: string;
  icon: string;
  permission?: string;
}

@Component({
  selector: 'app-main-layout',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    TranslatePipe,
    MatBadgeModule,
    MatMenuModule,
    MatIconModule,
    MatButtonModule,
    MatProgressBarModule,
    MatTooltipModule,
    MatDividerModule,
    BreadcrumbNavComponent,
    LanguageToggleComponent,
    ThemeToggleComponent,
    AvatarInitialsComponent,
  ],
  template: `
    <!-- Global HTTP progress bar: fixed to top of viewport -->
    @if (globalLoading()) {
      <mat-progress-bar
        mode="indeterminate"
        class="global-progress-bar"
        aria-label="Loading"
      />
    }

    <div class="main-layout" [class.main-layout--collapsed]="sidebarCollapsed()">
      <!-- ── Sidebar ───────────────────────────────────────────────────── -->
      <aside class="main-layout__sidebar" role="navigation" aria-label="Main navigation">
        <div class="main-layout__sidebar-header">
          <a routerLink="/dashboard" class="main-layout__brand" aria-label="Go to dashboard">
            @if (!sidebarCollapsed()) {
              <span class="main-layout__brand-text">{{ currentUser()?.organizationName || 'EthelPMS' }}</span>
            } @else {
              <span class="main-layout__brand-icon" aria-hidden="true">E</span>
            }
          </a>
          <button
            class="main-layout__collapse-btn"
            (click)="toggleSidebar()"
            [attr.aria-label]="sidebarCollapsed() ? 'Expand sidebar' : 'Collapse sidebar'"
            [matTooltip]="sidebarCollapsed() ? 'Expand' : 'Collapse'"
            matTooltipPosition="right"
          >
            <mat-icon>{{ sidebarCollapsed() ? 'chevron_right' : 'chevron_left' }}</mat-icon>
          </button>
        </div>

        <nav class="main-layout__nav">
          @for (item of visibleNavItems(); track item.path) {
            <a
              class="main-layout__nav-item"
              [routerLink]="item.path"
              routerLinkActive="main-layout__nav-item--active"
              [matTooltip]="sidebarCollapsed() ? (item.labelKey | translate) : ''"
              matTooltipPosition="right"
            >
              <mat-icon aria-hidden="true">{{ item.icon }}</mat-icon>
              @if (!sidebarCollapsed()) {
                <span class="main-layout__nav-label">{{ item.labelKey | translate }}</span>
              }
            </a>
          }
        </nav>
      </aside>

      <!-- ── Main content area ─────────────────────────────────────────── -->
      <div class="main-layout__content-wrapper">

        <!-- ── Topbar ───────────────────────────────────────────────── -->
        <header class="main-layout__topbar" role="banner">
          <div class="main-layout__topbar-left">
            <app-breadcrumb-nav />
          </div>

          <div class="main-layout__topbar-right">

            <!-- Platform Console link (SuperAdmin only) -->
            @if (isSuperAdmin()) {
              <a
                [href]="platformConsoleUrl"
                target="_blank"
                rel="noopener noreferrer"
                class="topbar-btn topbar-btn--console"
                [matTooltip]="'Open Platform Console to manage tenants'"
                aria-label="Open Platform Console"
              >
                <mat-icon>admin_panel_settings</mat-icon>
                @if (!sidebarCollapsed()) {
                  <span>Platform Console</span>
                }
              </a>
            }

            <app-theme-toggle />
            <app-language-toggle />

            <!-- Notifications bell with unread count badge -->
            <button
              mat-icon-button
              class="topbar-btn topbar-btn--icon"
              [routerLink]="'/notifications'"
              [matBadge]="unreadCount() > 0 ? unreadCount() : null"
              matBadgeColor="warn"
              matBadgeSize="small"
              [attr.aria-label]="unreadCount() > 0 ? (unreadCount() + ' unread notifications') : 'Notifications'"
              [matTooltip]="unreadCount() > 0 ? (unreadCount() + ' unread') : 'Notifications'"
            >
              <mat-icon>notifications</mat-icon>
            </button>

            <!-- User avatar / menu -->
            @if (user(); as u) {
              <button
                mat-button
                class="topbar-user-btn"
                [matMenuTriggerFor]="userMenu"
                [attr.aria-label]="'User menu for ' + u.firstName + ' ' + u.lastName"
              >
                <app-avatar-initials [firstName]="u.firstName" [lastName]="u.lastName" />
                <span class="topbar-user-name">{{ u.firstName }}</span>
                <mat-icon class="topbar-user-chevron">expand_more</mat-icon>
              </button>

              <mat-menu #userMenu="matMenu" xPosition="before">
                <div class="user-menu-header">
                  <div class="user-menu-name">{{ u.firstName }} {{ u.lastName }}</div>
                  <div class="user-menu-email">{{ u.email }}</div>
                </div>
                <mat-divider />
                <button mat-menu-item routerLink="/profile">
                  <mat-icon>manage_accounts</mat-icon>
                  My Account
                </button>
                <button mat-menu-item routerLink="/settings">
                  <mat-icon>settings</mat-icon>
                  Settings
                </button>
                <mat-divider />
                <button mat-menu-item (click)="logout()" class="logout-menu-item">
                  <mat-icon>logout</mat-icon>
                  Sign Out
                </button>
              </mat-menu>
            }

          </div>
        </header>

        <!-- ── Page content ─────────────────────────────────────────── -->
        <main class="main-layout__content" id="main-content" tabindex="-1">
          <router-outlet />
        </main>

      </div>
    </div>
  `,
  styles: [`
    // ── Global progress bar ──────────────────────────────────────────────
    .global-progress-bar {
      position: fixed;
      top: 0;
      left: 0;
      right: 0;
      z-index: 9999;
      height: 3px;
    }

    :host {
      display: block;
      height: 100vh;
    }

    .main-layout {
      display: grid;
      grid-template-columns: 260px 1fr;
      height: 100vh;
      transition: grid-template-columns 0.2s ease;

      &--collapsed {
        grid-template-columns: 64px 1fr;
      }
    }

    // ── Sidebar ──────────────────────────────────────────────────────────
    .main-layout__sidebar {
      background: var(--bg-sidebar, #1e293b);
      color: #e2e8f0;
      display: flex;
      flex-direction: column;
      overflow-y: auto;
      overflow-x: hidden;
    }

    .main-layout__sidebar-header {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 1rem;
      border-bottom: 1px solid rgba(255, 255, 255, 0.1);
      min-height: 64px;
      flex-shrink: 0;
    }

    .main-layout__brand {
      text-decoration: none;
      color: #ffffff;
      display: flex;
      align-items: center;
      overflow: hidden;
    }

    .main-layout__brand-text {
      font-size: 1.125rem;
      font-weight: 700;
      letter-spacing: -0.025em;
      white-space: nowrap;
      overflow: hidden;
      text-overflow: ellipsis;
    }

    .main-layout__brand-icon {
      font-size: 1.125rem;
      font-weight: 700;
      display: flex;
      align-items: center;
      justify-content: center;
      width: 32px;
      height: 32px;
      background: var(--accent-primary, #2563eb);
      border-radius: 8px;
      color: #ffffff;
      flex-shrink: 0;
    }

    .main-layout__collapse-btn {
      background: none;
      border: none;
      color: #94a3b8;
      cursor: pointer;
      padding: 4px;
      border-radius: 4px;
      display: flex;
      align-items: center;
      flex-shrink: 0;

      &:hover {
        color: #ffffff;
        background: rgba(255, 255, 255, 0.1);
      }
    }

    // ── Navigation ───────────────────────────────────────────────────────
    .main-layout__nav {
      flex: 1;
      padding: 0.5rem;
      display: flex;
      flex-direction: column;
      gap: 2px;
      overflow-y: auto;
    }

    .main-layout__nav-item {
      display: flex;
      align-items: center;
      gap: 0.75rem;
      padding: 0.625rem 0.75rem;
      border-radius: 8px;
      color: #cbd5e1;
      text-decoration: none;
      font-size: 0.875rem;
      font-weight: 500;
      transition: background 0.15s, color 0.15s;
      white-space: nowrap;
      overflow: hidden;

      mat-icon { flex-shrink: 0; font-size: 20px; width: 20px; height: 20px; }

      &:hover {
        background: rgba(255, 255, 255, 0.08);
        color: #ffffff;
      }

      &--active {
        background: var(--accent-primary, #2563eb);
        color: #ffffff;

        &:hover { background: var(--accent-primary, #2563eb); }
      }
    }

    .main-layout__nav-label {
      overflow: hidden;
      text-overflow: ellipsis;
    }

    // ── Content wrapper ──────────────────────────────────────────────────
    .main-layout__content-wrapper {
      display: flex;
      flex-direction: column;
      overflow: hidden;
    }

    // ── Topbar ───────────────────────────────────────────────────────────
    .main-layout__topbar {
      display: flex;
      align-items: center;
      justify-content: space-between;
      padding: 0 1.25rem;
      height: 64px;
      background: var(--bg-primary, #ffffff);
      border-bottom: 1px solid var(--border-color, #e5e7eb);
      flex-shrink: 0;
      gap: 1rem;
    }

    .main-layout__topbar-left {
      flex: 1;
      display: flex;
      align-items: center;
      overflow: hidden;
    }

    .main-layout__topbar-right {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      flex-shrink: 0;
    }

    .topbar-btn {
      display: inline-flex;
      align-items: center;
      gap: 0.375rem;

      &--console {
        padding: 0.375rem 0.75rem;
        background: rgba(37, 99, 235, 0.08);
        color: #2563eb;
        border: 1px solid rgba(37, 99, 235, 0.2);
        border-radius: 6px;
        font-size: 0.8125rem;
        font-weight: 500;
        text-decoration: none;
        transition: all 0.2s ease;

        mat-icon { font-size: 18px; width: 18px; height: 18px; }

        &:hover {
          background: #2563eb;
          color: #ffffff;
        }
      }

      &--icon {
        color: var(--text-secondary, #6b7280);
      }
    }

    .topbar-user-btn {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.25rem 0.5rem;
      border-radius: 8px;
      color: var(--text-primary, #111827);
      transition: background 0.15s;

      &:hover { background: var(--bg-secondary, #f3f4f6); }
    }

    .topbar-user-name {
      font-size: 0.875rem;
      font-weight: 500;
      max-width: 120px;
      overflow: hidden;
      text-overflow: ellipsis;
      white-space: nowrap;
    }

    .topbar-user-chevron {
      font-size: 18px;
      width: 18px;
      height: 18px;
      color: var(--text-secondary, #6b7280);
    }

    // ── User dropdown menu ───────────────────────────────────────────────
    .user-menu-header {
      padding: 0.75rem 1rem 0.5rem;
    }

    .user-menu-name {
      font-size: 0.875rem;
      font-weight: 600;
      color: var(--text-primary, #111827);
    }

    .user-menu-email {
      font-size: 0.75rem;
      color: var(--text-secondary, #6b7280);
      margin-top: 2px;
    }

    ::ng-deep .logout-menu-item {
      color: #ef4444 !important;
      mat-icon { color: #ef4444; }
    }

    // ── Main content ─────────────────────────────────────────────────────
    .main-layout__content {
      flex: 1;
      overflow-y: auto;
      padding: 1.5rem;
      background: var(--bg-secondary, #f9fafb);
    }

    // ── Responsive ───────────────────────────────────────────────────────
    @media (max-width: 768px) {
      .main-layout {
        grid-template-columns: 64px 1fr;
      }

      .main-layout__nav-label,
      .main-layout__brand-text,
      .topbar-btn--console span,
      .topbar-user-name,
      .topbar-user-chevron {
        display: none;
      }

      .main-layout__sidebar-header {
        justify-content: center;
      }

      .main-layout__collapse-btn {
        display: none;
      }
    }
  `]
})
export default class MainLayoutComponent implements OnInit, OnDestroy {
  private readonly store = inject(Store);
  private readonly permissionService = inject(PermissionService);
  private readonly router = inject(Router);
  private readonly notificationService = inject(NotificationService);

  private readonly subs = new Subscription();

  readonly user = this.store.selectSignal(selectCurrentUser);
  readonly currentUser = this.user;
  readonly isAuthenticated = this.store.selectSignal(selectIsAuthenticated);
  readonly sidebarCollapsed = this.store.selectSignal(selectUiSidebarCollapsed);
  readonly globalLoading = this.store.selectSignal(selectGlobalLoading);

  readonly unreadCount = signal(0);
  readonly isSuperAdmin = computed(() =>
    this.permissionService.isSuperAdmin() || (this.user()?.roles?.includes('SuperAdmin') ?? false)
  );

  readonly platformConsoleUrl = environment.platformConsoleUrl;

  readonly navItems: NavItem[] = [
    { path: '/dashboard', labelKey: 'nav.dashboard', icon: 'dashboard' },
    { path: '/users', labelKey: 'nav.users', icon: 'people' },
    { path: '/roles', labelKey: 'nav.roles', icon: 'admin_panel_settings' },
    { path: '/offices', labelKey: 'nav.offices', icon: 'business', permission: 'identity.offices.read' },
    { path: '/locations', labelKey: 'nav.locations', icon: 'location_on', permission: 'identity.locations.read' },
    { path: '/settings/organization', labelKey: 'nav.orgSettings', icon: 'corporate_fare', permission: 'orgsetup.organization.read' },
    { path: '/projects', labelKey: 'nav.projects', icon: 'folder_open' },
    { path: '/planning', labelKey: 'nav.planning', icon: 'event_note' },
    { path: '/reporting', labelKey: 'nav.reporting', icon: 'assessment' },
    { path: '/meal', labelKey: 'nav.meal', icon: 'monitoring' },
    { path: '/participants', labelKey: 'nav.participants', icon: 'groups' },
    { path: '/procurement', labelKey: 'nav.procurement', icon: 'shopping_cart' },
    { path: '/finance', labelKey: 'nav.finance', icon: 'account_balance' },
    { path: '/cash-bank', labelKey: 'nav.cashBank', icon: 'account_balance_wallet' },
    { path: '/governance', labelKey: 'nav.governance', icon: 'gavel' },
    { path: '/hr', labelKey: 'nav.hr', icon: 'badge' },
    { path: '/administration', labelKey: 'nav.administration', icon: 'business' },
    { path: '/assets', labelKey: 'nav.assets', icon: 'inventory_2' },
    { path: '/training', labelKey: 'nav.training', icon: 'school' },
    { path: '/travel', labelKey: 'nav.travel', icon: 'flight' },
    { path: '/field-ops', labelKey: 'nav.fieldOps', icon: 'location_searching' },
    { path: '/tasks', labelKey: 'nav.tasks', icon: 'task_alt' },
    { path: '/risk', labelKey: 'nav.risk', icon: 'warning' },
    { path: '/donors', labelKey: 'nav.donors', icon: 'volunteer_activism' },
    { path: '/chat', labelKey: 'nav.chat', icon: 'chat' },
    { path: '/notifications', labelKey: 'nav.notifications', icon: 'notifications' },
    { path: '/documents', labelKey: 'nav.documents', icon: 'description' },
    { path: '/feedback', labelKey: 'nav.feedback', icon: 'feedback' },
    { path: '/dashboards', labelKey: 'nav.dashboards', icon: 'analytics' },
    { path: '/settings', labelKey: 'nav.settings', icon: 'settings' },
    { path: '/knowledge', labelKey: 'nav.knowledge', icon: 'menu_book' },
    { path: '/partnerships', labelKey: 'nav.partnerships', icon: 'handshake' },
    { path: '/reports', labelKey: 'nav.reports', icon: 'summarize' },
    { path: '/import-export', labelKey: 'nav.importExport', icon: 'import_export' },
  ];

  readonly visibleNavItems = computed(() =>
    this.navItems.filter((item) => !item.permission || this.permissionService.hasPermission(item.permission))
  );

  ngOnInit(): void {
    // Load unread count immediately and after each navigation
    this.loadUnreadCount();
    const navSub = this.router.events
      .pipe(filter((e) => e instanceof NavigationEnd))
      .subscribe(() => this.loadUnreadCount());
    this.subs.add(navSub);

    // Poll every 60 seconds for new notifications
    const pollSub = interval(60_000).subscribe(() => this.loadUnreadCount());
    this.subs.add(pollSub);
  }

  ngOnDestroy(): void {
    this.subs.unsubscribe();
  }

  private loadUnreadCount(): void {
    this.notificationService.getUnreadCount().subscribe({
      next: (data) => this.unreadCount.set(data.count ?? 0),
      error: () => { /* silent — badge stays at last value */ },
    });
  }

  toggleSidebar(): void {
    this.store.dispatch(UiActions.toggleSidebar());
  }

  logout(): void {
    this.store.dispatch(AuthActions.logout());
  }
}
