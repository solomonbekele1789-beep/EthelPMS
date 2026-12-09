export interface AlertThreshold {
  id: string;
  metricName: string;
  warningThreshold: number;
  criticalThreshold: number;
  evaluationWindowMinutes: number;
  consecutiveBreachesForIncident: number;
  consecutiveBreachesCurrent: number;
  isEnabled: boolean;
  updatedAt: string;
}

export interface UpdateAlertThresholdDto {
  warningThreshold: number;
  criticalThreshold: number;
  evaluationWindowMinutes: number;
  consecutiveBreachesForIncident: number;
  isEnabled: boolean;
}
