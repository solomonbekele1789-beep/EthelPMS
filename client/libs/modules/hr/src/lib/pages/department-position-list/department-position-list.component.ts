import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatTableModule } from '@angular/material/table';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { HrService } from '../../services/hr.service';
import { DepartmentDto, PositionDto } from '../../models/hr.model';

@Component({
  selector: 'hr-department-position-list',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, MatTableModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatSelectModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toolbar">
      <h2>Departments</h2>
      <button mat-flat-button color="primary" (click)="showDeptForm.set(!showDeptForm())">{{ showDeptForm() ? 'Cancel' : 'Add Department' }}</button>
    </div>

    @if (showDeptForm()) {
      <form [formGroup]="deptForm" (ngSubmit)="submitDept()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Code</mat-label><input matInput formControlName="code" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Name</mat-label><input matInput formControlName="name" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Description</mat-label><input matInput formControlName="description" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="deptForm.invalid">Save</button>
      </form>
    }

    <table mat-table [dataSource]="departments()" class="full-width" style="margin-bottom: 32px;">
      <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.code }}</td></ng-container>
      <ng-container matColumnDef="name"><th mat-header-cell *matHeaderCellDef>Department</th><td mat-cell *matCellDef="let r">{{ r.name }}</td></ng-container>
      <ng-container matColumnDef="description"><th mat-header-cell *matHeaderCellDef>Description</th><td mat-cell *matCellDef="let r">{{ r.description }}</td></ng-container>
      <tr mat-header-row *matHeaderRowDef="deptCols"></tr>
      <tr mat-row *matRowDef="let row; columns: deptCols;"></tr>
    </table>

    <div class="toolbar">
      <h2>Positions</h2>
      <button mat-flat-button color="primary" (click)="showPosForm.set(!showPosForm())">{{ showPosForm() ? 'Cancel' : 'Add Position' }}</button>
    </div>

    @if (showPosForm()) {
      <form [formGroup]="posForm" (ngSubmit)="submitPos()" class="inline-form">
        <mat-form-field appearance="outline"><mat-label>Code</mat-label><input matInput formControlName="code" /></mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Title</mat-label><input matInput formControlName="title" /></mat-form-field>
        <mat-form-field appearance="outline">
          <mat-label>Department</mat-label>
          <mat-select formControlName="departmentId">
            @for (d of departments(); track d.id) { <mat-option [value]="d.id">{{ d.name }}</mat-option> }
          </mat-select>
        </mat-form-field>
        <mat-form-field appearance="outline"><mat-label>Grade</mat-label><input matInput formControlName="gradeLevel" /></mat-form-field>
        <button mat-flat-button color="primary" type="submit" [disabled]="posForm.invalid">Save</button>
      </form>
    }

    <table mat-table [dataSource]="positions()" class="full-width">
      <ng-container matColumnDef="code"><th mat-header-cell *matHeaderCellDef>Code</th><td mat-cell *matCellDef="let r">{{ r.code }}</td></ng-container>
      <ng-container matColumnDef="title"><th mat-header-cell *matHeaderCellDef>Position</th><td mat-cell *matCellDef="let r">{{ r.title }}</td></ng-container>
      <ng-container matColumnDef="departmentName"><th mat-header-cell *matHeaderCellDef>Department</th><td mat-cell *matCellDef="let r">{{ r.departmentName }}</td></ng-container>
      <ng-container matColumnDef="gradeLevel"><th mat-header-cell *matHeaderCellDef>Grade</th><td mat-cell *matCellDef="let r">{{ r.gradeLevel }}</td></ng-container>
      <tr mat-header-row *matHeaderRowDef="posCols"></tr>
      <tr mat-row *matRowDef="let row; columns: posCols;"></tr>
    </table>
  `,
  styles: [`
    .toolbar { display: flex; justify-content: space-between; align-items: center; margin-bottom: 12px; }
    .inline-form { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 12px; align-items: center; margin-bottom: 16px; }
    .full-width { width: 100%; }
  `],
})
export default class DepartmentPositionListComponent implements OnInit {
  private readonly service = inject(HrService);
  private readonly fb = inject(FormBuilder);

  readonly departments = signal<DepartmentDto[]>([]);
  readonly positions = signal<PositionDto[]>([]);
  readonly showDeptForm = signal(false);
  readonly showPosForm = signal(false);
  readonly deptCols = ['code', 'name', 'description'];
  readonly posCols = ['code', 'title', 'departmentName', 'gradeLevel'];

  readonly deptForm = this.fb.nonNullable.group({
    code: ['', Validators.required],
    name: ['', Validators.required],
    description: [''],
  });

  readonly posForm = this.fb.nonNullable.group({
    code: ['', Validators.required],
    title: ['', Validators.required],
    departmentId: ['', Validators.required],
    gradeLevel: [''],
  });

  ngOnInit(): void { this.load(); }
  load(): void {
    this.service.listDepartments().subscribe({ next: (d) => this.departments.set(d) });
    this.service.listPositions().subscribe({ next: (p) => this.positions.set(p) });
  }

  submitDept(): void {
    if (this.deptForm.invalid) return;
    this.service.createDepartment(this.deptForm.getRawValue()).subscribe({
      next: () => { this.showDeptForm.set(false); this.deptForm.reset(); this.load(); },
    });
  }

  submitPos(): void {
    if (this.posForm.invalid) return;
    this.service.createPosition(this.posForm.getRawValue()).subscribe({
      next: () => { this.showPosForm.set(false); this.posForm.reset(); this.load(); },
    });
  }
}
