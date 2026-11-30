import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { StrategicPlan, CreateStrategicPlanDto } from '../models/strategic-plan.model';

@Injectable({ providedIn: 'root' })
export class StrategicPlanService {
  private readonly baseUrl = '/api/v1/planning/strategic-plans';

  constructor(private http: HttpClient) {}

  getStrategicPlans(): Observable<StrategicPlan[]> {
    return this.http.get<StrategicPlan[]>(this.baseUrl);
  }

  getStrategicPlanById(id: string): Observable<StrategicPlan> {
    return this.http.get<StrategicPlan>(`${this.baseUrl}/${id}`);
  }

  createStrategicPlan(plan: CreateStrategicPlanDto): Observable<string> {
    return this.http.post<string>(this.baseUrl, plan);
  }

  updateStrategicPlan(id: string, plan: Partial<StrategicPlan>): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, plan);
  }
}
