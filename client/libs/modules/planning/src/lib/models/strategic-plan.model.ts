export interface StrategicPlan {
  id: string;
  title: string;
  startYear: number;
  endYear: number;
  vision?: string;
  mission?: string;
  status: string;
  objectives: StrategicObjective[];
  organizationId: string;
}

export interface StrategicObjective {
  id: string;
  strategicPlanId: string;
  code: string;
  title: string;
  description?: string;
  targetKpi?: string;
  baselineValue?: number;
  targetValue?: number;
  currentValue?: number;
  programmeId?: string;
  programmeName?: string;
}

export interface CreateStrategicPlanDto {
  title: string;
  startYear: number;
  endYear: number;
  vision?: string;
  mission?: string;
}
