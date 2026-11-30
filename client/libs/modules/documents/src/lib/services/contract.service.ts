import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { ApiService } from '@ethelpms/shared/core';
import { ContractRecordDto, CreateContractRecordRequest } from '../models/contract.model';

@Injectable({ providedIn: 'root' })
export class ContractService {
  private readonly api = inject(ApiService);

  listContracts(): Observable<ContractRecordDto[]> {
    return this.api.get<ContractRecordDto[]>('/documents/contracts');
  }

  getExpiringContracts(daysAhead = 30): Observable<ContractRecordDto[]> {
    return this.api.get<ContractRecordDto[]>('/documents/contracts/expiring', { daysAhead });
  }

  createContract(request: CreateContractRecordRequest): Observable<{ id: string }> {
    return this.api.post<{ id: string }>('/documents/contracts', request);
  }
}
