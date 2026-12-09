import { Component, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';

@Component({
  selector: 'mon-recommendation-card',
  standalone: true,
  imports: [MatCardModule, MatIconModule],
  template: `
    <mat-card class="rec-card">
      <div class="rec-header" [class]="'kind-' + kind()">
        <mat-icon>{{ kind() === 'emergency' ? 'bolt' : 'build' }}</mat-icon>
        <span>{{ title() }}</span>
      </div>
      <div class="rec-body">
        <p>{{ description() || 'No specific recommendation available yet.' }}</p>
      </div>
    </mat-card>
  `,
  styles: [`
    .rec-card { overflow: hidden; padding: 0; }
    .rec-header {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 12px 16px;
      font-weight: 600;
      font-size: 14px;
    }
    .kind-emergency { background: #fef3c7; color: #92400e; }
    .kind-permanent { background: #dbeafe; color: #1e40af; }
    .rec-body { padding: 16px; font-size: 14px; line-height: 1.5; }
    .rec-body p { margin: 0; }
  `],
})
export class RecommendationCardComponent {
  readonly kind = input<'emergency' | 'permanent'>('emergency');
  readonly title = input.required<string>();
  readonly description = input<string | null>(null);
}
