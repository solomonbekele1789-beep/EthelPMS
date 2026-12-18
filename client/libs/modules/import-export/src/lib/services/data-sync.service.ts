import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiService } from '@ethelpms/shared/core';

import {
  DataSyncConfigDto,
  CreateDataSyncRequest,
  UpdateDataSyncRequest,
  DataSyncRunResultDto,
  KoboConnectionTestDto,
  KoboSubmissionPreviewDto,
} from '../models/data-sync.model';

@Injectable({ providedIn: 'root' })
export class DataSyncService {
  private readonly api = inject(ApiService);

  list(): Observable<DataSyncConfigDto[]> {
    return this.api.get<DataSyncConfigDto[]>('/data-sync');
  }

  create(request: CreateDataSyncRequest): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/data-sync', request);
  }

  update(id: string, request: UpdateDataSyncRequest): Observable<void> {
    return this.api.put<void>(`/data-sync/${id}`, request);
  }

  delete(id: string): Observable<void> {
    return this.api.delete<void>(`/data-sync/${id}`);
  }

  trigger(id: string): Observable<DataSyncRunResultDto> {
    return this.api.post<DataSyncRunResultDto>(`/data-sync/${id}/trigger`, {});
  }

  testConnection(id: string): Observable<KoboConnectionTestDto> {
    return this.api.post<KoboConnectionTestDto>(`/data-sync/${id}/test`, {});
  }

  previewSubmissions(id: string, limit = 5): Observable<KoboSubmissionPreviewDto[]> {
    return this.api.post<KoboSubmissionPreviewDto[]>(`/data-sync/${id}/preview?limit=${limit}`, {});
  }
}
