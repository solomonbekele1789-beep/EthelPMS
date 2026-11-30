import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule, DecimalPipe } from '@angular/common';
import { MatTabsModule } from '@angular/material/tabs';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { FinancialStatementsService } from '../../services/financial-statements.service';
import { BalanceSheetDto, IncomeAndExpenditureDto, TrialBalanceDto } from '../../models/financial-statements.model';

@Component({
  selector: 'fund-accounting-financial-statements',
  standalone: true,
  imports: [CommonModule, DecimalPipe, MatTabsModule, MatTableModule, MatButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="stmt-page">
      <div class="toolbar">
        <h1>Statutory Financial Statements</h1>
        <button mat-stroked-button color="primary" (click)="loadAll()">Refresh</button>
      </div>

      <mat-tab-group>
        <mat-tab label="Trial Balance">
          @if (trialBalance(); as tb) {
            <p class="summary">
              Total Debits: <strong>{{ tb.grandTotalDebit | number: '1.2-2' }}</strong> ·
              Total Credits: <strong>{{ tb.grandTotalCredit | number: '1.2-2' }}</strong> ·
              Status: <strong>{{ tb.isBalanced ? 'Balanced' : 'Out of Balance' }}</strong>
            </p>
            <table mat-table [dataSource]="tb.rows" class="full-width">
              <ng-container matColumnDef="accountCode"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.accountCode }}</td></ng-container>
              <ng-container matColumnDef="accountName"><th mat-header-cell *matHeaderCellDef>Account</th><td mat-cell *matCellDef="let r">{{ r.accountName }}</td></ng-container>
              <ng-container matColumnDef="totalDebit"><th mat-header-cell *matHeaderCellDef>Debit</th><td mat-cell *matCellDef="let r">{{ r.totalDebit | number: '1.2-2' }}</td></ng-container>
              <ng-container matColumnDef="totalCredit"><th mat-header-cell *matHeaderCellDef>Credit</th><td mat-cell *matCellDef="let r">{{ r.totalCredit | number: '1.2-2' }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="tbCols"></tr>
              <tr mat-row *matRowDef="let row; columns: tbCols;"></tr>
            </table>
          }
        </mat-tab>

        <mat-tab label="Income &amp; Expenditure">
          @if (incomeExp(); as ie) {
            <p class="summary">
              Revenue: <strong>{{ ie.totalRevenue | number: '1.2-2' }}</strong> ·
              Expenses: <strong>{{ ie.totalExpenses | number: '1.2-2' }}</strong> ·
              Net Surplus / (Deficit): <strong>{{ ie.netSurplusOrDeficit | number: '1.2-2' }}</strong>
            </p>
            <h3>Revenue</h3>
            <table mat-table [dataSource]="ie.revenueLines" class="full-width">
              <ng-container matColumnDef="accountCode"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.accountCode }}</td></ng-container>
              <ng-container matColumnDef="accountName"><th mat-header-cell *matHeaderCellDef>Account</th><td mat-cell *matCellDef="let r">{{ r.accountName }}</td></ng-container>
              <ng-container matColumnDef="amount"><th mat-header-cell *matHeaderCellDef>Amount</th><td mat-cell *matCellDef="let r">{{ r.amount | number: '1.2-2' }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="lineCols"></tr>
              <tr mat-row *matRowDef="let row; columns: lineCols;"></tr>
            </table>
            <h3 style="margin-top: 20px;">Expenditure</h3>
            <table mat-table [dataSource]="ie.expenseLines" class="full-width">
              <ng-container matColumnDef="accountCode"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.accountCode }}</td></ng-container>
              <ng-container matColumnDef="accountName"><th mat-header-cell *matHeaderCellDef>Account</th><td mat-cell *matCellDef="let r">{{ r.accountName }}</td></ng-container>
              <ng-container matColumnDef="amount"><th mat-header-cell *matHeaderCellDef>Amount</th><td mat-cell *matCellDef="let r">{{ r.amount | number: '1.2-2' }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="lineCols"></tr>
              <tr mat-row *matRowDef="let row; columns: lineCols;"></tr>
            </table>
          }
        </mat-tab>

        <mat-tab label="Balance Sheet">
          @if (balanceSheet(); as bs) {
            <p class="summary">
              Total Assets: <strong>{{ bs.totalAssets | number: '1.2-2' }}</strong> ·
              Liabilities + Net Assets: <strong>{{ bs.totalLiabilitiesAndNetAssets | number: '1.2-2' }}</strong> ·
              Status: <strong>{{ bs.isBalanced ? 'Balanced' : 'Out of Balance' }}</strong>
            </p>
            <h3>Assets</h3>
            <table mat-table [dataSource]="bs.assetLines" class="full-width">
              <ng-container matColumnDef="accountCode"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.accountCode }}</td></ng-container>
              <ng-container matColumnDef="accountName"><th mat-header-cell *matHeaderCellDef>Account</th><td mat-cell *matCellDef="let r">{{ r.accountName }}</td></ng-container>
              <ng-container matColumnDef="amount"><th mat-header-cell *matHeaderCellDef>Amount</th><td mat-cell *matCellDef="let r">{{ r.amount | number: '1.2-2' }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="lineCols"></tr>
              <tr mat-row *matRowDef="let row; columns: lineCols;"></tr>
            </table>
            <h3 style="margin-top: 20px;">Liabilities</h3>
            <table mat-table [dataSource]="bs.liabilityLines" class="full-width">
              <ng-container matColumnDef="accountCode"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.accountCode }}</td></ng-container>
              <ng-container matColumnDef="accountName"><th mat-header-cell *matHeaderCellDef>Account</th><td mat-cell *matCellDef="let r">{{ r.accountName }}</td></ng-container>
              <ng-container matColumnDef="amount"><th mat-header-cell *matHeaderCellDef>Amount</th><td mat-cell *matCellDef="let r">{{ r.amount | number: '1.2-2' }}</td></ng-container>
              <tr mat-header-row *matHeaderRowDef="lineCols"></tr>
              <tr mat-row *matRowDef="let row; columns: lineCols;"></tr>
            </table>
          }
        </mat-tab>
      </mat-tab-group>
    </div>
  `,
  styles: [`
    .stmt-page { padding: 24px; }
    .toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 16px; }
    .summary { margin: 16px 0; font-size: 14px; }
    .full-width { width: 100%; }
  `],
})
export default class FinancialStatementsComponent implements OnInit {
  private readonly service = inject(FinancialStatementsService);
  readonly trialBalance = signal<TrialBalanceDto | null>(null);
  readonly incomeExp = signal<IncomeAndExpenditureDto | null>(null);
  readonly balanceSheet = signal<BalanceSheetDto | null>(null);
  readonly tbCols = ['accountCode', 'accountName', 'totalDebit', 'totalCredit'];
  readonly lineCols = ['accountCode', 'accountName', 'amount'];

  ngOnInit(): void { this.loadAll(); }

  loadAll(): void {
    this.service.getTrialBalance().subscribe({ next: (d) => this.trialBalance.set(d) });
    this.service.getIncomeAndExpenditure().subscribe({ next: (d) => this.incomeExp.set(d) });
    this.service.getBalanceSheet().subscribe({ next: (d) => this.balanceSheet.set(d) });
  }
}
