import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DatePipe, DecimalPipe } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { FinancialStatementsService } from '../../services/financial-statements.service';
import { PayableBillDto, ReceivableInvoiceDto } from '../../models/financial-statements.model';

@Component({
  selector: 'fund-accounting-apar-subledgers',
  standalone: true,
  imports: [CommonModule, DatePipe, DecimalPipe, ReactiveFormsModule, MatTabsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="apar-page">
      <h1>Accounts Payable &amp; Receivable</h1>
      <mat-tab-group>
        <mat-tab label="Accounts Payable (Bills)">
          <form [formGroup]="apForm" (ngSubmit)="createBill()" class="inline-form">
            <mat-form-field appearance="outline"><mat-label>Bill #</mat-label><input matInput formControlName="billNumber" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Vendor</mat-label><input matInput formControlName="vendorName" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Due Date</mat-label><input matInput type="date" formControlName="dueDate" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Amount</mat-label><input matInput type="number" formControlName="amount" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Description</mat-label><input matInput formControlName="description" /></mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="apForm.invalid">Add Bill</button>
          </form>
          <table mat-table [dataSource]="payables()" class="full-width">
            <ng-container matColumnDef="billNumber"><th mat-header-cell *matHeaderCellDef>Bill #</th><td mat-cell *matCellDef="let r">{{ r.billNumber }}</td></ng-container>
            <ng-container matColumnDef="vendorName"><th mat-header-cell *matHeaderCellDef>Vendor</th><td mat-cell *matCellDef="let r">{{ r.vendorName }}</td></ng-container>
            <ng-container matColumnDef="dueDate"><th mat-header-cell *matHeaderCellDef>Due</th><td mat-cell *matCellDef="let r">{{ r.dueDate | date: 'mediumDate' }}</td></ng-container>
            <ng-container matColumnDef="amount"><th mat-header-cell *matHeaderCellDef>Amount</th><td mat-cell *matCellDef="let r">{{ r.amount | number: '1.2-2' }} {{ r.currencyCode }}</td></ng-container>
            <ng-container matColumnDef="balanceDue"><th mat-header-cell *matHeaderCellDef>Balance</th><td mat-cell *matCellDef="let r">{{ r.balanceDue | number: '1.2-2' }}</td></ng-container>
            <ng-container matColumnDef="actions">
              <th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let r">
                @if (r.balanceDue > 0) { <button mat-button color="primary" (click)="payFull(r)">Mark Paid</button> }
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="apCols"></tr>
            <tr mat-row *matRowDef="let row; columns: apCols;"></tr>
          </table>
        </mat-tab>

        <mat-tab label="Accounts Receivable (Grants / Invoices)">
          <form [formGroup]="arForm" (ngSubmit)="createInvoice()" class="inline-form">
            <mat-form-field appearance="outline"><mat-label>Invoice #</mat-label><input matInput formControlName="invoiceNumber" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Donor / Payer</mat-label><input matInput formControlName="payerName" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Due Date</mat-label><input matInput type="date" formControlName="dueDate" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Amount</mat-label><input matInput type="number" formControlName="amount" /></mat-form-field>
            <mat-form-field appearance="outline"><mat-label>Description</mat-label><input matInput formControlName="description" /></mat-form-field>
            <button mat-flat-button color="primary" type="submit" [disabled]="arForm.invalid">Add Receivable</button>
          </form>
          <table mat-table [dataSource]="receivables()" class="full-width">
            <ng-container matColumnDef="invoiceNumber"><th mat-header-cell *matHeaderCellDef>Invoice #</th><td mat-cell *matCellDef="let r">{{ r.invoiceNumber }}</td></ng-container>
            <ng-container matColumnDef="payerName"><th mat-header-cell *matHeaderCellDef>Payer</th><td mat-cell *matCellDef="let r">{{ r.payerName }}</td></ng-container>
            <ng-container matColumnDef="dueDate"><th mat-header-cell *matHeaderCellDef>Due</th><td mat-cell *matCellDef="let r">{{ r.dueDate | date: 'mediumDate' }}</td></ng-container>
            <ng-container matColumnDef="amount"><th mat-header-cell *matHeaderCellDef>Amount</th><td mat-cell *matCellDef="let r">{{ r.amount | number: '1.2-2' }} {{ r.currencyCode }}</td></ng-container>
            <ng-container matColumnDef="balanceDue"><th mat-header-cell *matHeaderCellDef>Balance</th><td mat-cell *matCellDef="let r">{{ r.balanceDue | number: '1.2-2' }}</td></ng-container>
            <ng-container matColumnDef="actions">
              <th mat-header-cell *matHeaderCellDef>Actions</th>
              <td mat-cell *matCellDef="let r">
                @if (r.balanceDue > 0) { <button mat-button color="primary" (click)="receiveFull(r)">Mark Received</button> }
              </td>
            </ng-container>
            <tr mat-header-row *matHeaderRowDef="arCols"></tr>
            <tr mat-row *matRowDef="let row; columns: arCols;"></tr>
          </table>
        </mat-tab>
      </mat-tab-group>
    </div>
  `,
  styles: [`
    .apar-page { padding: 24px; }
    .inline-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(160px, 1fr)); gap: 12px; align-items: center; margin: 16px 0; }
    .full-width { width: 100%; }
  `],
})
export default class AparSubledgersComponent implements OnInit {
  private readonly service = inject(FinancialStatementsService);
  private readonly fb = inject(FormBuilder);

  readonly payables = signal<PayableBillDto[]>([]);
  readonly receivables = signal<ReceivableInvoiceDto[]>([]);
  readonly apCols = ['billNumber', 'vendorName', 'dueDate', 'amount', 'balanceDue', 'actions'];
  readonly arCols = ['invoiceNumber', 'payerName', 'dueDate', 'amount', 'balanceDue', 'actions'];

  readonly apForm = this.fb.nonNullable.group({
    billNumber: ['', Validators.required],
    vendorName: ['', Validators.required],
    dueDate: [new Date().toISOString().slice(0, 10), Validators.required],
    amount: [0, [Validators.required, Validators.min(1)]],
    currencyCode: ['ETB', Validators.required],
    description: ['', Validators.required],
  });

  readonly arForm = this.fb.nonNullable.group({
    invoiceNumber: ['', Validators.required],
    payerName: ['', Validators.required],
    dueDate: [new Date().toISOString().slice(0, 10), Validators.required],
    amount: [0, [Validators.required, Validators.min(1)]],
    currencyCode: ['ETB', Validators.required],
    description: ['', Validators.required],
  });

  ngOnInit(): void { this.load(); }
  load(): void {
    this.service.listPayables().subscribe({ next: (p) => this.payables.set(p) });
    this.service.listReceivables().subscribe({ next: (r) => this.receivables.set(r) });
  }

  createBill(): void {
    if (this.apForm.invalid) return;
    const v = this.apForm.getRawValue();
    this.service.createPayable({ ...v, billDate: new Date().toISOString(), dueDate: new Date(v.dueDate).toISOString() })
      .subscribe({ next: () => { this.apForm.reset({ currencyCode: 'ETB', amount: 0, dueDate: new Date().toISOString().slice(0, 10) }); this.load(); } });
  }

  payFull(bill: PayableBillDto): void {
    this.service.payBill(bill.id, bill.balanceDue).subscribe({ next: () => this.load() });
  }

  createInvoice(): void {
    if (this.arForm.invalid) return;
    const v = this.arForm.getRawValue();
    this.service.createReceivable({ ...v, invoiceDate: new Date().toISOString(), dueDate: new Date(v.dueDate).toISOString() })
      .subscribe({ next: () => { this.arForm.reset({ currencyCode: 'ETB', amount: 0, dueDate: new Date().toISOString().slice(0, 10) }); this.load(); } });
  }

  receiveFull(inv: ReceivableInvoiceDto): void {
    this.service.receiveInvoice(inv.id, inv.balanceDue).subscribe({ next: () => this.load() });
  }
}
