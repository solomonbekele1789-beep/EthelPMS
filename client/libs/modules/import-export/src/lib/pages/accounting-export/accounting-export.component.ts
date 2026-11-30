import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatDividerModule } from '@angular/material/divider';
import { TranslatePipe } from '@ngx-translate/core';
import { CORE_CONFIG } from '@ethelpms/shared/core';
import { inject } from '@angular/core';

@Component({
  selector: 'ethelpms-accounting-export',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    MatButtonModule,
    MatIconModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressSpinnerModule,
    MatDividerModule,
    TranslatePipe,
  ],
  template: `
    <div class="page-container">
      <div class="header">
        <h2>{{ 'importexport.accountingExport.title' | translate }}</h2>
        <p class="subtitle">{{ 'importexport.accountingExport.subtitle' | translate }}</p>
      </div>

      <form [formGroup]="dateRangeForm" class="date-range-form">
        <mat-form-field appearance="outline">
          <mat-label>{{ 'importexport.accountingExport.fromDate' | translate }}</mat-label>
          <input matInput type="date" formControlName="fromDate" />
        </mat-form-field>

        <mat-form-field appearance="outline">
          <mat-label>{{ 'importexport.accountingExport.toDate' | translate }}</mat-label>
          <input matInput type="date" formControlName="toDate" />
        </mat-form-field>
      </form>

      @if (dateRangeForm.invalid && dateRangeForm.touched) {
        <p class="form-error">{{ 'importexport.accountingExport.dateRequired' | translate }}</p>
      }

      <div class="export-cards">
        <!-- QuickBooks IIF -->
        <mat-card class="export-card">
          <mat-card-header>
            <mat-icon mat-card-avatar class="quickbooks-icon">account_balance</mat-icon>
            <mat-card-title>QuickBooks</mat-card-title>
            <mat-card-subtitle>{{ 'importexport.accountingExport.quickbooksDesc' | translate }}</mat-card-subtitle>
          </mat-card-header>
          <mat-card-content>
            <p class="format-info">
              <mat-icon class="inline-icon">description</mat-icon>
              {{ 'importexport.accountingExport.iifFormat' | translate }}
            </p>
            <p class="format-info">
              <mat-icon class="inline-icon">info</mat-icon>
              {{ 'importexport.accountingExport.iifDescription' | translate }}
            </p>
          </mat-card-content>
          <mat-card-actions>
            <button
              mat-raised-button
              color="primary"
              [disabled]="dateRangeForm.invalid || downloadingQb()"
              (click)="downloadQuickBooks()">
              @if (downloadingQb()) {
                <mat-spinner diameter="20"></mat-spinner>
              } @else {
                <mat-icon>download</mat-icon>
              }
              {{ 'importexport.accountingExport.downloadQuickBooks' | translate }}
            </button>
          </mat-card-actions>
        </mat-card>

        <mat-divider [vertical]="true" class="card-divider"></mat-divider>

        <!-- Sage 50 / Peachtree CSV -->
        <mat-card class="export-card">
          <mat-card-header>
            <mat-icon mat-card-avatar class="peachtree-icon">bar_chart</mat-icon>
            <mat-card-title>Sage 50 / Peachtree</mat-card-title>
            <mat-card-subtitle>{{ 'importexport.accountingExport.peachtreeDesc' | translate }}</mat-card-subtitle>
          </mat-card-header>
          <mat-card-content>
            <p class="format-info">
              <mat-icon class="inline-icon">description</mat-icon>
              {{ 'importexport.accountingExport.csvFormat' | translate }}
            </p>
            <p class="format-info">
              <mat-icon class="inline-icon">info</mat-icon>
              {{ 'importexport.accountingExport.csvDescription' | translate }}
            </p>
          </mat-card-content>
          <mat-card-actions>
            <button
              mat-raised-button
              color="accent"
              [disabled]="dateRangeForm.invalid || downloadingPt()"
              (click)="downloadPeachtree()">
              @if (downloadingPt()) {
                <mat-spinner diameter="20"></mat-spinner>
              } @else {
                <mat-icon>download</mat-icon>
              }
              {{ 'importexport.accountingExport.downloadPeachtree' | translate }}
            </button>
          </mat-card-actions>
        </mat-card>
      </div>

      @if (lastError()) {
        <div class="error-banner">
          <mat-icon>error</mat-icon>
          {{ lastError() }}
        </div>
      }
    </div>
  `,
  styles: [`
    .page-container { padding: 24px; }
    .header {
      margin-bottom: 24px;
      h2 { margin: 0 0 4px; font-size: 24px; font-weight: 500; }
      .subtitle { margin: 0; color: rgba(0,0,0,.6); font-size: 14px; }
    }
    .date-range-form {
      display: flex; gap: 16px; margin-bottom: 24px; flex-wrap: wrap;
      mat-form-field { width: 200px; }
    }
    .form-error { color: #f44336; margin: -16px 0 16px; font-size: 14px; }
    .export-cards {
      display: flex; gap: 24px; align-items: flex-start; flex-wrap: wrap;
    }
    .export-card {
      flex: 1; min-width: 280px; max-width: 420px;
    }
    .card-divider { height: auto; align-self: stretch; margin: 0 8px; }
    .quickbooks-icon { color: #2ca01c; }
    .peachtree-icon { color: #1565c0; }
    .format-info {
      display: flex; align-items: center; gap: 8px;
      color: rgba(0,0,0,.6); font-size: 13px; margin: 8px 0;
    }
    .inline-icon { font-size: 16px; width: 16px; height: 16px; }
    mat-card-actions { padding: 8px 16px 16px; }
    .error-banner {
      display: flex; align-items: center; gap: 8px;
      background: #ffebee; padding: 12px 16px; border-radius: 8px;
      margin-top: 24px; color: #c62828; font-weight: 500;
    }
  `],
})
export default class AccountingExportComponent {
  private readonly fb = inject(FormBuilder);
  private readonly http = inject(HttpClient);
  private readonly config = inject(CORE_CONFIG);

  downloadingQb = signal(false);
  downloadingPt = signal(false);
  lastError = signal('');

  readonly dateRangeForm = this.fb.nonNullable.group({
    fromDate: ['', Validators.required],
    toDate: ['', Validators.required],
  });

  downloadQuickBooks(): void {
    if (this.dateRangeForm.invalid) {
      this.dateRangeForm.markAllAsTouched();
      return;
    }
    const { fromDate, toDate } = this.dateRangeForm.getRawValue();
    this.downloadingQb.set(true);
    this.lastError.set('');
    const url = `${this.config.apiBaseUrl}/import-export/accounting-exports/quickbooks?fromDate=${fromDate}&toDate=${toDate}`;
    this.http.get(url, { responseType: 'blob', withCredentials: true }).subscribe({
      next: (blob) => {
        this.triggerDownload(blob, `quickbooks_journal_${fromDate}_${toDate}.iif`);
        this.downloadingQb.set(false);
      },
      error: (err) => {
        this.downloadingQb.set(false);
        this.lastError.set('Failed to download QuickBooks export. Please try again.');
        console.error('QB export error', err);
      },
    });
  }

  downloadPeachtree(): void {
    if (this.dateRangeForm.invalid) {
      this.dateRangeForm.markAllAsTouched();
      return;
    }
    const { fromDate, toDate } = this.dateRangeForm.getRawValue();
    this.downloadingPt.set(true);
    this.lastError.set('');
    const url = `${this.config.apiBaseUrl}/import-export/accounting-exports/peachtree?fromDate=${fromDate}&toDate=${toDate}`;
    this.http.get(url, { responseType: 'blob', withCredentials: true }).subscribe({
      next: (blob) => {
        this.triggerDownload(blob, `peachtree_journal_${fromDate}_${toDate}.csv`);
        this.downloadingPt.set(false);
      },
      error: (err) => {
        this.downloadingPt.set(false);
        this.lastError.set('Failed to download Peachtree/Sage 50 export. Please try again.');
        console.error('Peachtree export error', err);
      },
    });
  }

  private triggerDownload(blob: Blob, filename: string): void {
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = url;
    link.download = filename;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
  }
}
