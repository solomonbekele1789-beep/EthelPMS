export type DataSourceType = 'KoboToolbox' | 'ODK' | 'CommCare' | 'CustomApi';

export interface DataSyncConfigDto {
  id: string;
  name: string;
  sourceType: DataSourceType;
  sourceUrl: string;
  formId: string | null;
  hasApiKey: boolean;
  targetModule: string;
  targetEntityType: string;
  mappingConfig: string;
  syncFrequency: string | null;
  lastSyncAt: string | null;
  lastSyncedSubmissionId: number | null;
  lastSyncStatus: string | null;
  lastSyncSummary: string | null;
  isActive: boolean;
}

export interface CreateDataSyncRequest {
  name: string;
  sourceType: DataSourceType;
  sourceUrl: string;
  apiKey?: string;
  formId?: string;
  targetModule: string;
  targetEntityType: string;
  mappingConfig: string;
  syncFrequency?: string;
}

export interface UpdateDataSyncRequest {
  id: string;
  name: string;
  sourceUrl: string;
  apiKey?: string;
  formId?: string;
  mappingConfig: string;
  syncFrequency?: string;
  isActive: boolean;
}

export interface DataSyncRunResultDto {
  configId: string;
  status: string;
  fetchedCount: number;
  createdCount: number;
  skippedDuplicateCount: number;
  failedCount: number;
  highestSubmissionId: number | null;
  summary: string;
  errors: string[];
}

export interface KoboFieldDescriptorDto {
  name: string;
  type: string;
  label: string | null;
}

export interface KoboConnectionTestDto {
  connected: boolean;
  formId: string;
  assetName: string | null;
  deploymentSubmissionCount: number;
  error: string | null;
  fields: KoboFieldDescriptorDto[];
}

export interface KoboSubmissionPreviewDto {
  externalSubmissionId: string;
  submissionTime: string | null;
  rawFields: Record<string, string | null>;
  mappedFields: Record<string, string | null>;
}
