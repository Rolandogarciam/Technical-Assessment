import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { Paged } from './paging';
import { BusinessType, CreateQuoteRequest, Quote, QuoteListQuery, ReviewRules, StartDateWindow } from './quote.models';

@Injectable({ providedIn: 'root' })
export class QuotesApi {
  private readonly http = inject(HttpClient);

  businessTypes(): Observable<BusinessType[]> {
    return this.http.get<BusinessType[]>('/api/rating/business-types');
  }

  startDateWindow(): Observable<StartDateWindow> {
    return this.http.get<StartDateWindow>('/api/rating/start-date-window');
  }

  reviewRules(): Observable<ReviewRules> {
    return this.http.get<ReviewRules>('/api/rating/review-rules');
  }

  review(id: string, decision: 'Approve' | 'Reject', notes: string): Observable<Quote> {
    return this.http.post<Quote>(`/api/quotes/${encodeURIComponent(id)}/review`, { decision, notes });
  }

  create(request: CreateQuoteRequest): Observable<Quote> {
    return this.http.post<Quote>('/api/quotes', request);
  }

  list(query: QuoteListQuery): Observable<Paged<Quote>> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(query)) {
      if (value !== undefined && value !== null && value !== '') params = params.set(key, String(value));
    }
    return this.http.get<Paged<Quote>>('/api/quotes', { params });
  }

  get(id: string): Observable<Quote> {
    return this.http.get<Quote>(`/api/quotes/${encodeURIComponent(id)}`);
  }
}
