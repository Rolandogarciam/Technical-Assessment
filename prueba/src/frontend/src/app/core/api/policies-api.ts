import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Paged } from './paging';
import { Policy, PolicySearchQuery, PolicySummary } from './policy.models';

@Injectable({ providedIn: 'root' })
export class PoliciesApi {
  private readonly http = inject(HttpClient);

  search(query: PolicySearchQuery): Observable<Paged<PolicySummary>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') params = params.set(key, String(value));
    }
    return this.http.get<Paged<PolicySummary>>('/api/policies', { params });
  }

  get(id: string): Observable<Policy> {
    return this.http.get<Policy>(`/api/policies/${encodeURIComponent(id)}`);
  }

  endorse(id: string, body: { newInsuredValue: number | null; effectiveDate: string | null; reason: string }): Observable<Policy> {
    return this.http.post<Policy>(`/api/policies/${encodeURIComponent(id)}/endorsements`, body);
  }

  cancel(id: string, body: { effectiveDate: string | null; reason: string }): Observable<Policy> {
    return this.http.post<Policy>(`/api/policies/${encodeURIComponent(id)}/cancellation`, body);
  }

  issue(quoteId: string, reason: string | null): Observable<Policy> {
    return this.http.post<Policy>(`/api/quotes/${encodeURIComponent(quoteId)}/issue`, { reason });
  }
}
