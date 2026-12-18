import { Component, ChangeDetectionStrategy, computed, inject, OnInit, signal, TemplateRef, viewChild } from '@angular/core';
import { ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { Store } from '@ngrx/store';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatChipsModule } from '@angular/material/chips';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatTooltipModule } from '@angular/material/tooltip';
import { DatePipe, JsonPipe } from '@angular/common';
import { TranslatePipe } from '@ngx-translate/core';
import {
  PageHeaderComponent,
  DataTableComponent,
  TableColumn,
  NotificationService,
} from '@ethelpms/shared/ui';
import { HasPermissionDirective } from '@ethelpms/shared/core';
import { ImportExportActions } from '../../store/import-export.actions';
import {
  selectDataSyncConfigs,
  selectImportExportLoading,
} from '../../store/import-export.selectors';
import {
  DataSyncConfigDto,
  DataSourceType,
  CreateDataSyncRequest,
  UpdateDataSyncRequest,
  KoboConnectionTestDto,
  KoboSubmissionPreviewDto,
} from '../../models/data-sync.model';
import { DataSyncService } from '../../services/data-sync.service';

@Component({
  selector: 'ethel-data-sync-list',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatIconModule,
    MatChipsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatSlideToggleModule,
    MatProgressSpinnerModule,
    MatTooltipModule,
    DatePipe,
    JsonPipe,
    TranslatePipe,
    PageHeaderComponent,
    DataTableComponent,
    HasPermissionDirective,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-page-header [title]="'importexport.sync.title' | translate">
      <button mat-flat-button color="primary" *appHasPermission="'importexport.sync.create'"
              (click)="onShowCreateForm()">
        <mat-icon>add</mat-icon>
        {{ 'importexport.sync.create' | translate }}
      </button>
    </app-page-header>

    <!-- Create / Edit Form -->
    @if (showForm()) {
      <div class="sync-form">
        <h4>{{ editing() ? ('importexport.sync.edit' | translate) : ('importexport.sync.create' | translate) }}</h4>
        <form [formGroup]="form" (ngSubmit)="onSubmitForm()">
          <div class="form-grid">
            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.name' | translate }}</mat-label>
              <input matInput formControlName="name" placeholder="e.g. Adama Cohort Kobo Form" />
              @if (form.controls.name.hasError('required')) {
                <mat-error>Name is required</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.sourceType' | translate }}</mat-label>
              <mat-select formControlName="sourceType">
                @for (st of sourceTypes; track st) {
                  <mat-option [value]="st">{{ st }}</mat-option>
                }
              </mat-select>
              @if (form.controls.sourceType.hasError('required')) {
                <mat-error>Source type is required</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.sourceUrl' | translate }}</mat-label>
              <input matInput formControlName="sourceUrl" placeholder="https://kf.kobotoolbox.org" />
              @if (form.controls.sourceUrl.hasError('required')) {
                <mat-error>Source URL is required</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.apiKey' | translate }}</mat-label>
              <input matInput formControlName="apiKey" type="password"
                     [placeholder]="editing() ? 'Leave blank to keep existing API token' : 'KoboToolbox API Token'" />
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.formId' | translate }}</mat-label>
              <input matInput formControlName="formId" placeholder="e.g. aBcDeFgHiJkLmN1234" />
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.targetModule' | translate }}</mat-label>
              <mat-select formControlName="targetModule" (selectionChange)="onTargetModuleChanged($event.value)">
                @for (m of modules; track m) {
                  <mat-option [value]="m">{{ m }}</mat-option>
                }
              </mat-select>
              @if (form.controls.targetModule.hasError('required')) {
                <mat-error>Target module is required</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.targetEntityType' | translate }}</mat-label>
              <input matInput formControlName="targetEntityType" placeholder="Participant / IndicatorMeasurement / FeedbackItem" />
              @if (form.controls.targetEntityType.hasError('required')) {
                <mat-error>Target entity type is required</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline">
              <mat-label>{{ 'importexport.fields.syncFrequency' | translate }}</mat-label>
              <input matInput formControlName="syncFrequency" placeholder="e.g. 0 */6 * * * (optional cron)" />
            </mat-form-field>

            <div class="full-width mapping-toolbar">
              <span>Mapping Configuration (Kobo question name -&gt; EthelPMS target field)</span>
              <button mat-stroked-button type="button" (click)="applySampleMapping()">
                <mat-icon>auto_fix_high</mat-icon>
                Insert Sample Mapping
              </button>
            </div>

            <mat-form-field appearance="outline" class="full-width">
              <mat-label>{{ 'importexport.fields.mappingConfig' | translate }}</mat-label>
              <textarea matInput formControlName="mappingConfig" rows="5"
                        placeholder='{"first_name": "firstName", "last_name": "lastName", "gender": "gender"}'></textarea>
              @if (form.controls.mappingConfig.hasError('required')) {
                <mat-error>Mapping config is required</mat-error>
              }
            </mat-form-field>

            @if (editing()) {
              <div class="toggle-row">
                <mat-slide-toggle formControlName="isActive">
                  {{ 'importexport.fields.isActive' | translate }}
                </mat-slide-toggle>
              </div>
            }
          </div>
          <div class="form-actions">
            <button mat-button type="button" (click)="onCancelForm()">{{ 'common.cancel' | translate }}</button>
            <button mat-flat-button color="primary" type="submit"
                    [disabled]="form.invalid || submitting()">
              @if (submitting()) {
                <mat-spinner diameter="20"></mat-spinner>
              } @else {
                {{ 'common.save' | translate }}
              }
            </button>
          </div>
        </form>
      </div>
    }

    <!-- KoboToolbox Connection Inspector / Preview -->
    @if (inspectingConfig(); as cfg) {
      <div class="kobo-inspector">
        <div class="inspector-header">
          <div>
            <h4>KoboToolbox Inspector — {{ cfg.name }}</h4>
            <div class="webhook-row">
              <span>Webhook URL (for Kobo REST Services):</span>
              <code>{{ getWebhookUrl(cfg.id) }}</code>
              <button mat-button type="button" (click)="copyText(getWebhookUrl(cfg.id))">Copy</button>
            </div>
          </div>
          <div class="inspector-actions">
            <button mat-stroked-button type="button" (click)="onPreviewSubmissions(cfg)" [disabled]="inspectLoading()">
              <mat-icon>preview</mat-icon> Preview 5 Submissions
            </button>
            <button mat-button type="button" (click)="closeInspector()">Close</button>
          </div>
        </div>

        @if (inspectLoading()) {
          <mat-spinner diameter="28"></mat-spinner>
        }

        @if (testResult(); as tr) {
          <div class="test-summary" [class.ok]="tr.connected" [class.err]="!tr.connected">
            @if (tr.connected) {
              <strong>Connected:</strong> {{ tr.assetName || tr.formId }} ({{ tr.deploymentSubmissionCount }} submissions on Kobo)
            } @else {
              <strong>Connection Failed:</strong> {{ tr.error }}
            }
          </div>

          @if (tr.fields.length > 0) {
            <div class="field-chips">
              <div class="chips-title">Discovered Kobo Form Fields ({{ tr.fields.length }}):</div>
              <div class="chips-wrap">
                @for (f of tr.fields; track f.name) {
                  <mat-chip [matTooltip]="(f.label || '') + ' [' + f.type + ']'">
                    {{ f.name }} <span class="type-tag">({{ f.type }})</span>
                  </mat-chip>
                }
              </div>
            </div>
          }
        }

        @if (previewItems().length > 0) {
          <div class="preview-list">
            <h5>Latest Submissions Preview (Raw -&gt; Mapped)</h5>
            @for (item of previewItems(); track item.externalSubmissionId) {
              <div class="preview-card">
                <div><strong>Kobo _id:</strong> {{ item.externalSubmissionId }} ({{ item.submissionTime | date:'short' }})</div>
                <pre>{{ item.mappedFields | json }}</pre>
              </div>
            }
          </div>
        }
      </div>
    }

    <app-data-table
      [columns]="columns()"
      [data]="configs()"
      [loading]="loading()"
      emptyTitle="No data sync configurations"
      emptyMessage="Create a KoboToolbox sync configuration to pull field submissions automatically.">
    </app-data-table>

    <ng-template #sourceTypeTpl let-row>
      <mat-chip>{{ row.sourceType }}</mat-chip>
    </ng-template>

    <ng-template #activeTpl let-row>
      <mat-chip [class.active-chip]="row.isActive" [class.inactive-chip]="!row.isActive">
        {{ row.isActive ? 'Active' : 'Inactive' }}
      </mat-chip>
    </ng-template>

    <ng-template #lastSyncTpl let-row>
      @if (row.lastSyncAt) {
        <div>{{ row.lastSyncAt | date:'short' }}</div>
        @if (row.lastSyncSummary) {
          <small class="sync-summary">{{ row.lastSyncStatus }} — {{ row.lastSyncSummary }}</small>
        }
      } @else {
        Never
      }
    </ng-template>

    <ng-template #actionsTpl let-row>
      @if (row.sourceType === 'KoboToolbox') {
        <button mat-icon-button matTooltip="Test Connection & Inspect Kobo Fields"
                *appHasPermission="'importexport.sync.read'" (click)="onTestConnection(row)">
          <mat-icon>wifi_tethering</mat-icon>
        </button>
      }
      <button mat-icon-button matTooltip="Sync Now"
              *appHasPermission="'importexport.sync.update'" (click)="onTriggerSync(row)">
        <mat-icon>sync</mat-icon>
      </button>
      <button mat-icon-button matTooltip="Edit"
              *appHasPermission="'importexport.sync.update'" (click)="onEdit(row)">
        <mat-icon>edit</mat-icon>
      </button>
      <button mat-icon-button matTooltip="Delete"
              *appHasPermission="'importexport.sync.delete'" (click)="onDelete(row)">
        <mat-icon>delete</mat-icon>
      </button>
    </ng-template>
  `,
  styles: `
    :host { display: block; }
    .sync-form, .kobo-inspector {
      margin-bottom: 1.5rem;
      padding: 1rem;
      border: 1px solid rgba(0, 0, 0, 0.12);
      border-radius: 8px;
      background: #fff;
    }
    .sync-form h4, .kobo-inspector h4 { margin: 0 0 0.75rem; }
    .form-grid {
      display: grid;
      grid-template-columns: 1fr 1fr;
      gap: 0 1.5rem;
    }
    .full-width { grid-column: 1 / -1; }
    .mapping-toolbar {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 0.5rem;
      font-size: 0.875rem;
      color: rgba(0, 0, 0, 0.7);
    }
    .toggle-row { grid-column: 1 / -1; margin-bottom: 1rem; }
    .form-actions {
      display: flex;
      justify-content: flex-end;
      gap: 0.5rem;
      margin-top: 0.5rem;
    }
    .inspector-header { display: flex; justify-content: space-between; align-items: flex-start; gap: 1rem; flex-wrap: wrap; }
    .inspector-actions { display: flex; gap: 0.5rem; }
    .webhook-row { display: flex; align-items: center; gap: 0.5rem; flex-wrap: wrap; font-size: 0.85rem; margin-bottom: 0.5rem; }
    .webhook-row code { background: #f5f5f5; padding: 2px 6px; border-radius: 4px; }
    .test-summary { padding: 0.5rem 0.75rem; border-radius: 6px; margin-top: 0.5rem; }
    .test-summary.ok { background: #e8f5e9; color: #1b5e20; }
    .test-summary.err { background: #ffebee; color: #b71c1c; }
    .field-chips { margin-top: 0.75rem; }
    .chips-title { font-size: 0.85rem; font-weight: 500; margin-bottom: 0.5rem; }
    .chips-wrap { display: flex; flex-wrap: wrap; gap: 0.4rem; }
    .type-tag { opacity: 0.65; font-size: 0.75rem; }
    .preview-list { margin-top: 1rem; display: grid; gap: 0.5rem; }
    .preview-card { background: #fafafa; padding: 0.5rem; border-radius: 4px; border: 1px solid #eee; }
    .preview-card pre { margin: 0.25rem 0 0; font-size: 0.78rem; overflow-x: auto; }
    .sync-summary { display: block; color: rgba(0, 0, 0, 0.6); font-size: 0.75rem; }
    .active-chip { --mdc-chip-elevated-container-color: #c8e6c9; }
    .inactive-chip { --mdc-chip-elevated-container-color: #e0e0e0; }
  `,
})
export default class DataSyncListComponent implements OnInit {
  private readonly store = inject(Store);
  private readonly fb = inject(FormBuilder);
  private readonly dataSyncService = inject(DataSyncService);
  private readonly notification = inject(NotificationService);

  readonly configs = this.store.selectSignal(selectDataSyncConfigs);
  readonly loading = this.store.selectSignal(selectImportExportLoading);

  readonly showForm = signal(false);
  readonly editing = signal(false);
  readonly editingId = signal('');
  readonly submitting = signal(false);

  readonly inspectingConfig = signal<DataSyncConfigDto | null>(null);
  readonly inspectLoading = signal(false);
  readonly testResult = signal<KoboConnectionTestDto | null>(null);
  readonly previewItems = signal<KoboSubmissionPreviewDto[]>([]);

  readonly modules = ['Participants', 'MEAL', 'Feedback', 'Projects', 'FundAccounting', 'Assets', 'Training', 'Procurement'];
  readonly sourceTypes: DataSourceType[] = ['KoboToolbox', 'ODK', 'CommCare', 'CustomApi'];

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required]],
    sourceType: ['KoboToolbox' as string, [Validators.required]],
    sourceUrl: ['https://kf.kobotoolbox.org', [Validators.required]],
    apiKey: [''],
    formId: [''],
    targetModule: ['Participants' as string, [Validators.required]],
    targetEntityType: ['Participant', [Validators.required]],
    mappingConfig: ['', [Validators.required]],
    syncFrequency: [''],
    isActive: [true],
  });

  readonly sourceTypeTpl = viewChild<TemplateRef<unknown>>('sourceTypeTpl');
  readonly activeTpl = viewChild<TemplateRef<unknown>>('activeTpl');
  readonly lastSyncTpl = viewChild<TemplateRef<unknown>>('lastSyncTpl');
  readonly actionsTpl = viewChild<TemplateRef<unknown>>('actionsTpl');

  readonly columns = computed<TableColumn[]>(() => [
    { key: 'name', label: 'Name', sortable: true },
    { key: 'sourceType', label: 'Source', template: this.sourceTypeTpl() },
    { key: 'targetModule', label: 'Target Module' },
    { key: 'targetEntityType', label: 'Entity Type' },
    { key: 'syncFrequency', label: 'Frequency' },
    { key: 'isActive', label: 'Status', template: this.activeTpl() },
    { key: 'lastSyncAt', label: 'Last Sync', template: this.lastSyncTpl() },
    { key: 'actions', label: '', template: this.actionsTpl() },
  ]);

  ngOnInit(): void {
    this.store.dispatch(ImportExportActions.loadSyncConfigs());
  }

  onShowCreateForm(): void {
    this.editing.set(false);
    this.editingId.set('');
    this.form.reset({
      sourceType: 'KoboToolbox',
      sourceUrl: 'https://kf.kobotoolbox.org',
      targetModule: 'Participants',
      targetEntityType: 'Participant',
      isActive: true,
    });
    this.applySampleMapping();
    this.showForm.set(true);
  }

  onTargetModuleChanged(mod: string): void {
    const defaultEntity = mod === 'MEAL'
      ? 'IndicatorMeasurement'
      : mod === 'Feedback'
        ? 'FeedbackItem'
        : mod === 'Participants'
          ? 'Participant'
          : mod;
    this.form.patchValue({ targetEntityType: defaultEntity });
  }

  applySampleMapping(): void {
    const mod = this.form.controls.targetModule.value;
    let sample: Record<string, unknown>;
    if (mod === 'MEAL') {
      sample = {
        fields: {
          indicator_value: 'value',
          reporting_period: 'period',
          male_count: 'male',
          female_count: 'female',
          notes: 'notes',
        },
        defaults: {
          mealIndicatorId: '<PUT-MEAL-INDICATOR-GUID-HERE>',
        },
      };
    } else if (mod === 'Feedback') {
      sample = {
        complaint_text: 'description',
        feedback_type: 'type',
        priority: 'priority',
        submitter_name: 'submitterName',
        phone: 'submitterContact',
        location: 'location',
      };
    } else {
      sample = {
        first_name: 'firstName',
        last_name: 'lastName',
        gender: 'gender',
        phone: 'phone',
        id_number: 'idNumber',
        region: 'region',
        zone: 'zone',
        woreda: 'woreda',
        kebele: 'kebele',
      };
    }
    this.form.patchValue({ mappingConfig: JSON.stringify(sample, null, 2) });
  }

  onEdit(row: DataSyncConfigDto): void {
    this.editing.set(true);
    this.editingId.set(row.id);
    this.form.patchValue({
      name: row.name,
      sourceType: row.sourceType,
      sourceUrl: row.sourceUrl,
      apiKey: '',
      formId: row.formId ?? '',
      targetModule: row.targetModule,
      targetEntityType: row.targetEntityType,
      mappingConfig: row.mappingConfig ?? '',
      syncFrequency: row.syncFrequency ?? '',
      isActive: row.isActive,
    });
    this.showForm.set(true);
  }

  onCancelForm(): void {
    this.showForm.set(false);
    this.form.reset();
  }

  onSubmitForm(): void {
    if (this.form.invalid) return;
    this.submitting.set(true);
    const value = this.form.getRawValue();

    if (this.editing()) {
      const request: UpdateDataSyncRequest = {
        id: this.editingId(),
        name: value.name,
        sourceUrl: value.sourceUrl,
        apiKey: value.apiKey || undefined,
        formId: value.formId || undefined,
        mappingConfig: value.mappingConfig,
        syncFrequency: value.syncFrequency || undefined,
        isActive: value.isActive,
      };
      this.dataSyncService.update(this.editingId(), request).subscribe({
        next: () => {
          this.submitting.set(false);
          this.showForm.set(false);
          this.notification.success('Sync configuration updated');
          this.store.dispatch(ImportExportActions.loadSyncConfigs());
        },
        error: () => {
          this.submitting.set(false);
          this.notification.error('Failed to update sync configuration');
        },
      });
    } else {
      const request: CreateDataSyncRequest = {
        name: value.name,
        sourceType: value.sourceType as DataSourceType,
        sourceUrl: value.sourceUrl,
        apiKey: value.apiKey || undefined,
        formId: value.formId || undefined,
        targetModule: value.targetModule,
        targetEntityType: value.targetEntityType,
        mappingConfig: value.mappingConfig,
        syncFrequency: value.syncFrequency || undefined,
      };
      this.dataSyncService.create(request).subscribe({
        next: () => {
          this.submitting.set(false);
          this.showForm.set(false);
          this.form.reset();
          this.notification.success('Sync configuration created');
          this.store.dispatch(ImportExportActions.loadSyncConfigs());
        },
        error: () => {
          this.submitting.set(false);
          this.notification.error('Failed to create sync configuration');
        },
      });
    }
  }

  onTriggerSync(row: DataSyncConfigDto): void {
    this.dataSyncService.trigger(row.id).subscribe({
      next: (res) => {
        if (res.status === 'Failed') {
          this.notification.error(`Sync failed: ${res.summary}`);
        } else {
          this.notification.success(`${row.name}: ${res.summary}`);
        }
        this.store.dispatch(ImportExportActions.loadSyncConfigs());
      },
      error: () => this.notification.error('Failed to execute sync'),
    });
  }

  onTestConnection(row: DataSyncConfigDto): void {
    this.inspectingConfig.set(row);
    this.testResult.set(null);
    this.previewItems.set([]);
    this.inspectLoading.set(true);

    this.dataSyncService.testConnection(row.id).subscribe({
      next: (res) => {
        this.testResult.set(res);
        this.inspectLoading.set(false);
      },
      error: () => {
        this.inspectLoading.set(false);
        this.notification.error('Failed to test KoboToolbox connection');
      },
    });
  }

  onPreviewSubmissions(row: DataSyncConfigDto): void {
    this.inspectLoading.set(true);
    this.dataSyncService.previewSubmissions(row.id, 5).subscribe({
      next: (items) => {
        this.previewItems.set(items);
        this.inspectLoading.set(false);
      },
      error: () => {
        this.inspectLoading.set(false);
        this.notification.error('Failed to load submission preview');
      },
    });
  }

  closeInspector(): void {
    this.inspectingConfig.set(null);
    this.testResult.set(null);
    this.previewItems.set([]);
  }

  getWebhookUrl(configId: string): string {
    return `${window.location.origin}/api/v1/data-sync/kobo/webhook/${configId}`;
  }

  copyText(text: string): void {
    navigator.clipboard?.writeText(text);
    this.notification.success('Copied to clipboard');
  }

  onDelete(row: DataSyncConfigDto): void {
    this.store.dispatch(ImportExportActions.deleteSyncConfig({ id: row.id }));
    this.notification.success('Sync configuration deleted');
  }
}
