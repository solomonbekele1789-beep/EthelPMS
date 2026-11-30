import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Programme, CreateProgrammeDto } from '../models/programme.model';

@Injectable({ providedIn: 'root' })
export class ProgrammeService {
  private readonly baseUrl = '/api/v1/programmes';

  constructor(private http: HttpClient) {}

  getProgrammes(params?: { status?: string; sector?: string }): Observable<Programme[]> {
    let httpParams = new HttpParams();
    if (params?.status) httpParams = httpParams.set('status', params.status);
    if (params?.sector) httpParams = httpParams.set('sector', params.sector);

    return this.http.get<Programme[]>(this.baseUrl, { params: httpParams });
  }

  getProgrammeById(id: string): Observable<Programme> {
    return this.http.get<Programme>(`${this.baseUrl}/${id}`);
  }

  createProgramme(programme: CreateProgrammeDto): Observable<string> {
    return this.http.post<string>(this.baseUrl, programme);
  }

  updateProgramme(id: string, programme: Partial<Programme>): Observable<void> {
    return this.http.put<void>(`${this.baseUrl}/${id}`, programme);
  }

  closeProgramme(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/close`, {});
  }
}
