import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_BASE_PATH } from './api.config';
import { CharacterDetails, CharacterSummary } from './models';

/** All HTTP to the backend goes through here. */
@Injectable({ providedIn: 'root' })
export class CharacterApiService {
  private readonly http = inject(HttpClient);
  private readonly basePath = inject(API_BASE_PATH);

  /** Characters whose name contains `query`; a blank query lists everyone. */
  search(query: string): Observable<CharacterSummary[]> {
    const term = query.trim();
    const params = term ? new HttpParams().set('search', term) : undefined;
    return this.http.get<CharacterSummary[]>(`${this.basePath}/characters`, { params });
  }

  getDetails(id: number): Observable<CharacterDetails> {
    return this.http.get<CharacterDetails>(`${this.basePath}/characters/${id}`);
  }
}
