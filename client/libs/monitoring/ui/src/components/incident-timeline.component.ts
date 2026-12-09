import { Component, computed, input, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { IncidentOccurrence } from '@ethelpms/monitoring/data-access';

@Component({
  selector: 'mon-incident-timeline',
  standalone: true,
  imports: [DatePipe, MatButtonModule],
  template: `
    @if (occurrences().length === 0) {
      <p class="empty">No individual occurrences recorded.</p>
    } @else {
      <div class="timeline">
        @for (occ of visibleOccurrences(); track occ.id) {
          <div class="timeline-row">
            <div class="dot"></div>
            <div class="info">
              <div class="time">{{ occ.occurredAt | date: 'medium' }}</div>
              <div class="meta">
                <span>Tenant: <strong>{{ occ.tenantName || occ.tenantId || 'Platform' }}</strong></span>
                @if (occ.traceId) {
                  <span class="trace">Trace: <code>{{ occ.traceId }}</code></span>
                }
              </div>
            </div>
          </div>
        }
      </div>
      @if (occurrences().length > pageSize()) {
        <div class="pager">
          <button mat-stroked-button (click)="showMore()">
            Show more ({{ visibleOccurrences().length }} of {{ occurrences().length }})
          </button>
        </div>
      }
    }
  `,
  styles: [`
    .timeline { display: flex; flex-direction: column; gap: 12px; padding: 8px 0; }
    .timeline-row { display: flex; gap: 12px; align-items: flex-start; padding-bottom: 10px; border-bottom: 1px solid #e2e8f0; }
    .dot { width: 10px; height: 10px; border-radius: 50%; background: #7c3aed; margin-top: 6px; flex-shrink: 0; }
    .time { font-size: 13px; font-weight: 600; }
    .meta { display: flex; gap: 16px; flex-wrap: wrap; font-size: 12px; color: #64748b; margin-top: 2px; }
    .trace code { background: #f1f5f9; padding: 1px 5px; border-radius: 4px; }
    .pager { margin-top: 12px; }
    .empty { color: #64748b; }
  `],
})
export class IncidentTimelineComponent {
  readonly occurrences = input<IncidentOccurrence[]>([]);
  readonly pageSize = signal(20);

  readonly visibleOccurrences = computed(() =>
    this.occurrences().slice(0, this.pageSize())
  );

  showMore(): void {
    this.pageSize.update((v) => v + 20);
  }
}
