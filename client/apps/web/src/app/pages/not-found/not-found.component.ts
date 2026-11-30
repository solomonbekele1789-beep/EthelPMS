import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found',
  standalone: true,
  imports: [RouterLink],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="not-found">
      <div class="not-found__content">
        <div class="not-found__code">404</div>
        <h1 class="not-found__title">Page Not Found</h1>
        <p class="not-found__message">
          The page you're looking for doesn't exist or has been moved.
        </p>
        <div class="not-found__actions">
          <a routerLink="/dashboard" class="not-found__btn not-found__btn--primary">
            <span class="icon">home</span>
            Go to Dashboard
          </a>
          <button class="not-found__btn not-found__btn--secondary" onclick="history.back()">
            <span class="icon">arrow_back</span>
            Go Back
          </button>
        </div>
      </div>
    </div>
  `,
  styles: [`
    .not-found {
      display: flex;
      align-items: center;
      justify-content: center;
      min-height: 100%;
      padding: 2rem;
    }

    .not-found__content {
      text-align: center;
      max-width: 480px;
    }

    .not-found__code {
      font-size: 7rem;
      font-weight: 800;
      line-height: 1;
      background: linear-gradient(135deg, #2563eb, #7c3aed);
      -webkit-background-clip: text;
      -webkit-text-fill-color: transparent;
      background-clip: text;
      margin-bottom: 1rem;
      letter-spacing: -4px;
    }

    .not-found__title {
      font-size: 1.75rem;
      font-weight: 700;
      color: var(--text-primary, #111827);
      margin: 0 0 0.75rem;
    }

    .not-found__message {
      color: var(--text-secondary, #6b7280);
      font-size: 1rem;
      margin: 0 0 2rem;
      line-height: 1.6;
    }

    .not-found__actions {
      display: flex;
      gap: 1rem;
      justify-content: center;
      flex-wrap: wrap;
    }

    .not-found__btn {
      display: inline-flex;
      align-items: center;
      gap: 0.5rem;
      padding: 0.625rem 1.25rem;
      border-radius: 8px;
      font-size: 0.9375rem;
      font-weight: 500;
      cursor: pointer;
      text-decoration: none;
      transition: all 0.2s ease;
      border: none;

      &--primary {
        background: #2563eb;
        color: #ffffff;

        &:hover {
          background: #1d4ed8;
          transform: translateY(-1px);
          box-shadow: 0 4px 12px rgba(37, 99, 235, 0.3);
        }
      }

      &--secondary {
        background: var(--bg-primary, #ffffff);
        color: var(--text-primary, #374151);
        border: 1px solid var(--border-color, #e5e7eb);

        &:hover {
          background: var(--bg-secondary, #f9fafb);
        }
      }
    }

    .icon {
      font-family: 'Material Symbols Outlined', sans-serif;
      font-size: 20px;
      line-height: 1;
    }
  `]
})
export default class NotFoundComponent {}
