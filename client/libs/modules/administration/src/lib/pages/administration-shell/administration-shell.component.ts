import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTabsModule } from '@angular/material/tabs';
import { MatCardModule } from '@angular/material/card';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AdministrationService } from '../../services/administration.service';
import {
  AdministrationSummaryDto,
  AdminServiceRequestDto,
  OfficeFacilityDto,
  OfficeSupplyItemDto,
} from '../../models/administration.model';

@Component({
  selector: 'administration-shell',
  standalone: true,
  imports: [
    CommonModule, DecimalPipe, ReactiveFormsModule,
    MatTabsModule, MatCardModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="adm-page">
      <h1>Administration Management</h1>
      <p class="subtitle">Offices &amp; facilities, consumable office supplies, and internal administrative service requests.</p>

      @if (summary(); as s) {
        <div class="kpi-row">
          <mat-card class="kpi"><div class="lbl">Active Facilities</div><div class="val">{{ s.activeFacilities }}</div></mat-card>
          <mat-card class="kpi"><div class="lbl">Supply Items</div><div class="val">{{ s.supplyItemsCount }}</div></mat-card>
          <mat-card class="kpi"><div class="lbl">Low Stock Supplies</div><div class="val warn">{{ s.lowStockSupplies }}</div></mat-card>
          <mat-card class="kpi"><div class="lbl">Open Admin Requests</div><div class="val">{{ s.openRequests }}</div></mat-card>
        </div>
      }

      <mat-tab-group>
        <mat-tab label="Service Requests">
          <form [formGroup]="reqForm" (ngSubmit)="createRequest()" class="inline-form">
            <mat-form-field appearance="outline"><mat-label>Request #</mat-label><input matInput formControlName="requestNumber" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Subject</mat-label><input matInput formControlName="subject" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Description</mat-label><input matInput formControlName="description" /></mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="reqForm.invalid">Submit Request</button>
          </form>
          <table mat-table [dataSource]="requests()" class="full-width">
            <ng-container matColumnDef="requestNumber"><th mat-header-cell *matHeaderCellDef>#</th><td mat-cell *matCellDef="let r">{{ r.requestNumber }}</td></ng-container>
            <ng-container matColumnDef="subject"><th mat-header-cell *matHeaderCellDef>Subject</th><td mat-cell *matCellDef="let r">{{ r.subject }}</td></ng-container>
            <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Status</th><td mat-cell *matCellDef="let r">{{ reqStatus(r.status) }}</td></ng-container>
            <ng-container matColumnDef="actions">
              <th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let r">
                @if (r.status === 1) { <button mat-button color="primary" (click)="approveReq(r.id)">Approve</button> }
                @if (r.status === 2) { <button mat-button color="accent" (click)="completeReq(r.id)">Complete</button> }
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="reqCols"></tr>
            <tr mat-row *matRowDef="let row; columns: reqCols;"></tr>
          </table>
        </mat-tab>

        <mat-tab label="Facilities">
          <form [formGroup]="facForm" (ngSubmit)="createFacility()" class="inline-form">
            <mat-form-field appearance="outline"><mat-label>Code</mat-label><input matInput formControlName="code" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Facility Name</mat-label><input matInput formControlName="name" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Address</mat-label><input matInput formControlName="address" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Capacity</mat-label><input matInput type="number" formControlName="capacity" /></mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="facForm.invalid">Add Facility</button>
          </form>
          <table mat-table [dataSource]="facilities()" class="full-width">
            <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.code }}</td></ng-container>
            <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Name</th><td mat-cell *matCellDef="let r">{{ r.name }}</td></ng-container>
            <ng-container matColumnDef="address"><th mat-header-cell *matHeaderCellDef>Address</th><td mat-cell *matCellDef="let r">{{ r.address }}</td></ng-container>
            <ng-container matColumnDef="capacity"><th mat-header-cell *matHeaderCellDef>Capacity</th><td mat-cell *matCellDef="let r">{{ r.capacity }}</td></ng-container>
            <tr mat-header-row *matHeaderRowDef="facCols"></tr>
            <tr mat-row *matRowDef="let row; columns: facCols;"></tr>
          </table>
        </mat-tab>

        <mat-tab label="Office Supplies">
          <form [formGroup]="supForm" (ngSubmit)="createSupply()" class="inline-form">
            <mat-form-field appearance="outline"><mat-label>SKU</mat-label><input matInput formControlName="sku" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Item Name</mat-label><input matInput formControlName="name" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Category</mat-label><input matInput formControlName="category" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Qty</mat-label><input matInput type="number" formControlName="quantityOnHand" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Reorder Level</mat-label><input matInput type="number" formControlName="reorderLevel" /></mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="supForm.invalid">Add Supply</button>
          </form>
          <table mat-table [dataSource]="supplies()" class="full-width">
            <ng-container matColumnDef="sku"><th mat-header-cell *matHeaderCellDef>SKU</th><td mat-cell *matCellDef="let r">{{ r.sku }}</td></ng-container>
            <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Item</th><td mat-cell *matCellDef="let r">{{ r.name }}</td></ng-container>
            <ng-container matColumnDef="quantityOnHand"><th mat-header-cell *matHeaderCellDef>On Hand</th><td mat-cell *matCellDef="let r">{{ r.quantityOnHand | number: '1.0-2' }} {{ r.unitOfMeasure }}</td></ng-container>
            <ng-container matColumnDef="status"><th mat-header-cell *matHeaderCellDef>Stock Status</th><td mat-cell *matCellDef="let r">{{ r.needsReorder ? 'Low Stock' : 'OK' }}</td></ng-container>
            <tr mat-header-row *matHeaderRowDef="supCols"></tr>
            <tr mat-row *matRowDef="let row; columns: supCols;"></tr>
          </table>
        </mat-tab>
      </mat-tab-group>
    </div>
  `,
  styles: [`
    .adm-page { padding: 24px; }
    .subtitle { color: #64748b; margin-bottom: 16px; }
    .kpi-row { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 12px; margin-bottom: 20px; }
    .kpi { padding: 14px 16px; }
    .lbl { font-size: 12px; color: #64748b; }
    .val { font-size: 22px; font-weight: 600; }
    .val.warn { color: #b91c1c; }
    .inline-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 12px; align-items: center; margin: 16px 0; }
    .full-width { width: 100%; }
  `],
})
export default class AdministrationShellComponent implements OnInit {
  private readonly service = inject(AdministrationService);
  private readonly fb = inject(FormBuilder);

  readonly summary = signal<AdministrationSummaryDto | null>(null);
  readonly facilities = signal<OfficeFacilityDto[]>([]);
  readonly supplies = signal<OfficeSupplyItemDto[]>([]);
  readonly requests = signal<AdminServiceRequestDto[]>([]);

  readonly reqCols = ['requestNumber', 'subject', 'status', 'actions'];
  readonly facCols = ['code', 'name', 'address', 'capacity'];
  readonly supCols = ['sku', 'name', 'quantityOnHand', 'status'];

  readonly reqForm = this.fb.nonNullable.group({
    requestNumber: ['', Validators.required],
    category: [1, Validators.required],
    priority: [2, Validators.required],
    subject: ['', Validators.required],
    description: ['', Validators.required],
  });

  readonly facForm = this.fb.nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    facilityType: [1, Validators.required],
    address: ['', Validators.required],
    capacity: [20, Validators.required],
  });

  readonly supForm = this.fb.nonNullable.group({
    sku: ['', Validators.required],
    name: ['', Validators.required],
    category: ['Stationery', Validators.required],
    unitOfMeasure: ['Unit', Validators.required],
    quantityOnHand: [10, Validators.required],
    reorderLevel: [5, Validators.required],
  });

  ngOnInit(): void { this.loadAll(); }

  loadAll(): void {
    this.service.getSummary().subscribe({ next: (s) => this.summary.set(s) });
    this.service.listRequests().subscribe({ next: (r) => this.requests.set(r) });
    this.service.listFacilities().subscribe({ next: (f) => this.facilities.set(f) });
    this.service.listSupplies().subscribe({ next: (s) => this.supplies.set(s) });
  }

  reqStatus(s: number): string {
    return ({ 1: 'Submitted', 2: 'Approved', 3: 'In Progress', 4: 'Completed', 5: 'Rejected' } as Record<number, string>)[s] ?? 'Submitted';
  }

  createRequest(): void {
    if (this.reqForm.invalid) return;
    this.service.createRequest(this.reqForm.getRawValue()).subscribe({ next: () => { this.reqForm.reset({ category: 1, priority: 2 }); this.loadAll(); } });
  }

  approveReq(id: string): void { this.service.approveRequest(id).subscribe({ next: () => this.loadAll() }); }
  completeReq(id: string): void { this.service.completeRequest(id).subscribe({ next: () => this.loadAll() }); }

  createFacility(): void {
    if (this.facForm.invalid) return;
    this.service.createFacility(this.facForm.getRawValue()).subscribe({ next: () => { this.facForm.reset({ facilityType: 1, capacity: 20 }); this.loadAll(); } });
  }

  createSupply(): void {
    if (this.supForm.invalid) return;
    this.service.createSupply(this.supForm.getRawValue()).subscribe({ next: () => { this.supForm.reset({ category: 'Stationery', unitOfMeasure: 'Unit', quantityOnHand: 10, reorderLevel: 5 }); this.loadAll(); } });
  }
}
