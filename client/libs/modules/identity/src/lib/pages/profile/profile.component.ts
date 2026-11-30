import {
  ChangeDetectionStrategy,
  Component,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormBuilder,
  FormGroup,
  ReactiveFormsModule,
  Validators,
  AbstractControl,
  ValidationErrors,
} from '@angular/forms';
import { Store } from '@ngrx/store';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatChipsModule } from '@angular/material/chips';
import { TranslatePipe } from '@ngx-translate/core';
import {
  AuthActions,
  AuthService,
  selectCurrentUser,
} from '@ethelpms/shared/core';
import { AvatarInitialsComponent, NotificationService } from '@ethelpms/shared/ui';

function passwordMatchValidator(group: AbstractControl): ValidationErrors | null {
  const pw = group.get('newPassword')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return pw && confirm && pw !== confirm ? { mismatch: true } : null;
}

@Component({
  selector: 'identity-profile',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatDividerModule,
    MatProgressSpinnerModule,
    MatChipsModule,
    TranslatePipe,
    AvatarInitialsComponent,
  ],
  template: `
    <div class="profile-page">
      <div class="profile-header">
        <h1 class="profile-title">My Account</h1>
        <p class="profile-subtitle">Manage your personal information and security settings</p>
      </div>

      @if (user(); as u) {
        <div class="profile-grid">

          <!-- ── Identity card ───────────────────────────────────────── -->
          <mat-card class="profile-card">
            <mat-card-content>
              <div class="identity-section">
                <app-avatar-initials
                  [firstName]="u.firstName"
                  [lastName]="u.lastName"
                  [size]="72"
                />
                <div class="identity-info">
                  <div class="identity-name">{{ u.firstName }} {{ u.lastName }}</div>
                  <div class="identity-email">{{ u.email }}</div>
                  <div class="identity-org">{{ u.organizationName }}</div>
                  @if (u.officeName) {
                    <div class="identity-office">
                      <span class="icon">business</span> {{ u.officeName }}
                    </div>
                  }
                </div>
              </div>

              <mat-divider class="section-divider" />

              <h3 class="section-heading">Assigned Roles</h3>
              <mat-chip-set>
                @for (role of u.roles; track role) {
                  <mat-chip>{{ role }}</mat-chip>
                }
                @empty {
                  <span class="empty-hint">No roles assigned</span>
                }
              </mat-chip-set>
            </mat-card-content>
          </mat-card>

          <!-- ── Change Password card ────────────────────────────────── -->
          <mat-card class="profile-card">
            <mat-card-header>
              <mat-card-title>
                <span class="icon card-icon">lock</span>
                Change Password
              </mat-card-title>
              <mat-card-subtitle>Use a strong, unique password at least 8 characters long</mat-card-subtitle>
            </mat-card-header>

            <mat-card-content>
              <form [formGroup]="passwordForm" (ngSubmit)="submitPassword()" class="profile-form">
                <mat-form-field appearance="outline" class="full-width">
                  <mat-label>Current Password</mat-label>
                  <input matInput [type]="showCurrent() ? 'text' : 'password'" formControlName="currentPassword" autocomplete="current-password" />
                  <button type="button" mat-icon-button matSuffix (click)="showCurrent.set(!showCurrent())" [attr.aria-label]="'Toggle current password visibility'">
                    <mat-icon>{{ showCurrent() ? 'visibility_off' : 'visibility' }}</mat-icon>
                  </button>
                  @if (passwordForm.get('currentPassword')?.hasError('required') && passwordForm.get('currentPassword')?.touched) {
                    <mat-error>Current password is required</mat-error>
                  }
                </mat-form-field>

                <mat-form-field appearance="outline" class="full-width">
                  <mat-label>New Password</mat-label>
                  <input matInput [type]="showNew() ? 'text' : 'password'" formControlName="newPassword" autocomplete="new-password" />
                  <button type="button" mat-icon-button matSuffix (click)="showNew.set(!showNew())" [attr.aria-label]="'Toggle new password visibility'">
                    <mat-icon>{{ showNew() ? 'visibility_off' : 'visibility' }}</mat-icon>
                  </button>
                  @if (passwordForm.get('newPassword')?.hasError('required') && passwordForm.get('newPassword')?.touched) {
                    <mat-error>New password is required</mat-error>
                  }
                  @if (passwordForm.get('newPassword')?.hasError('minlength') && passwordForm.get('newPassword')?.touched) {
                    <mat-error>Password must be at least 8 characters</mat-error>
                  }
                </mat-form-field>

                <mat-form-field appearance="outline" class="full-width">
                  <mat-label>Confirm New Password</mat-label>
                  <input matInput [type]="showConfirm() ? 'text' : 'password'" formControlName="confirmPassword" autocomplete="new-password" />
                  <button type="button" mat-icon-button matSuffix (click)="showConfirm.set(!showConfirm())" [attr.aria-label]="'Toggle confirm password visibility'">
                    <mat-icon>{{ showConfirm() ? 'visibility_off' : 'visibility' }}</mat-icon>
                  </button>
                  @if (passwordForm.hasError('mismatch') && passwordForm.get('confirmPassword')?.touched) {
                    <mat-error>Passwords do not match</mat-error>
                  }
                </mat-form-field>

                @if (passwordError()) {
                  <div class="form-error-banner" role="alert">
                    <span class="icon">error_outline</span>
                    {{ passwordError() }}
                  </div>
                }

                <div class="form-actions">
                  <button
                    mat-flat-button
                    color="primary"
                    type="submit"
                    [disabled]="passwordForm.invalid || savingPassword()"
                  >
                    @if (savingPassword()) {
                      <mat-spinner diameter="18" />
                    } @else {
                      <mat-icon>lock_reset</mat-icon>
                    }
                    Update Password
                  </button>
                </div>
              </form>
            </mat-card-content>
          </mat-card>

          <!-- ── Session card ────────────────────────────────────────── -->
          <mat-card class="profile-card profile-card--danger">
            <mat-card-header>
              <mat-card-title>
                <span class="icon card-icon">logout</span>
                Sign Out
              </mat-card-title>
              <mat-card-subtitle>Sign out of your current session on this device</mat-card-subtitle>
            </mat-card-header>
            <mat-card-content>
              <p class="danger-text">
                You will be redirected to the login page and your in-memory session tokens will be cleared.
              </p>
              <button mat-stroked-button color="warn" (click)="logout()">
                <mat-icon>logout</mat-icon>
                Sign Out
              </button>
            </mat-card-content>
          </mat-card>

        </div>
      }
    </div>
  `,
  styles: [`
    .profile-page {
      max-width: 900px;
    }

    .profile-header {
      margin-bottom: 1.5rem;
    }

    .profile-title {
      font-size: 1.5rem;
      font-weight: 700;
      color: var(--text-primary, #111827);
      margin: 0 0 0.25rem;
    }

    .profile-subtitle {
      font-size: 0.875rem;
      color: var(--text-secondary, #6b7280);
      margin: 0;
    }

    .profile-grid {
      display: grid;
      gap: 1.5rem;
      grid-template-columns: 1fr 1fr;

      @media (max-width: 768px) {
        grid-template-columns: 1fr;
      }
    }

    .profile-card {
      &--danger {
        border-left: 4px solid #ef4444;
      }
    }

    .identity-section {
      display: flex;
      align-items: flex-start;
      gap: 1.25rem;
      padding: 0.5rem 0;
    }

    .identity-info {
      flex: 1;
    }

    .identity-name {
      font-size: 1.25rem;
      font-weight: 700;
      color: var(--text-primary, #111827);
      margin-bottom: 4px;
    }

    .identity-email {
      font-size: 0.875rem;
      color: var(--text-secondary, #6b7280);
      margin-bottom: 4px;
    }

    .identity-org {
      font-size: 0.8125rem;
      font-weight: 600;
      color: var(--accent-primary, #2563eb);
      margin-bottom: 4px;
    }

    .identity-office {
      font-size: 0.8125rem;
      color: var(--text-secondary, #6b7280);
      display: flex;
      align-items: center;
      gap: 4px;
    }

    .section-divider {
      margin: 1rem 0;
    }

    .section-heading {
      font-size: 0.875rem;
      font-weight: 600;
      color: var(--text-primary, #111827);
      margin: 0 0 0.75rem;
    }

    .empty-hint {
      font-size: 0.8125rem;
      color: var(--text-secondary, #9ca3af);
    }

    .card-icon {
      font-size: 20px;
      vertical-align: middle;
      margin-right: 4px;
    }

    .profile-form {
      display: flex;
      flex-direction: column;
      gap: 0.25rem;
      margin-top: 0.75rem;
    }

    .full-width {
      width: 100%;
    }

    .form-error-banner {
      display: flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.625rem 0.875rem;
      background: rgba(239, 68, 68, 0.08);
      border: 1px solid rgba(239, 68, 68, 0.3);
      border-radius: 6px;
      color: #b91c1c;
      font-size: 0.875rem;
    }

    .form-actions {
      display: flex;
      justify-content: flex-end;
      padding-top: 0.5rem;
    }

    .danger-text {
      font-size: 0.875rem;
      color: var(--text-secondary, #6b7280);
      margin: 0 0 1rem;
      line-height: 1.6;
    }

    .icon {
      font-family: 'Material Symbols Outlined', sans-serif;
      font-size: 18px;
      line-height: 1;
      vertical-align: middle;
    }
  `]
})
export default class ProfileComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly authService = inject(AuthService);
  private readonly fb = inject(FormBuilder);
  private readonly notify = inject(NotificationService);

  readonly user = this.store.selectSignal(selectCurrentUser);

  readonly showCurrent = signal(false);
  readonly showNew = signal(false);
  readonly showConfirm = signal(false);
  readonly savingPassword = signal(false);
  readonly passwordError = signal<string | null>(null);

  passwordForm!: FormGroup;

  ngOnInit(): void {
    this.passwordForm = this.fb.group(
      {
        currentPassword: ['', [Validators.required]],
        newPassword: ['', [Validators.required, Validators.minLength(8)]],
        confirmPassword: ['', [Validators.required]],
      },
      { validators: passwordMatchValidator }
    );
  }

  submitPassword(): void {
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }
    this.savingPassword.set(true);
    this.passwordError.set(null);

    const { currentPassword, newPassword } = this.passwordForm.value;

    this.authService.changePassword(currentPassword, newPassword).subscribe({
      next: () => {
        this.savingPassword.set(false);
        this.passwordForm.reset();
        this.notify.success('Password updated successfully');
      },
      error: (err) => {
        this.savingPassword.set(false);
        this.passwordError.set(
          err?.error?.detail ?? err?.error?.title ?? 'Failed to update password. Please check your current password.'
        );
      },
    });
  }

  logout(): void {
    this.store.dispatch(AuthActions.logout());
  }
}
