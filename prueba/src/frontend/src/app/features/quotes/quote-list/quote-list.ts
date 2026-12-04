import { ChangeDetectionStrategy, Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzPaginationModule } from 'ng-zorro-antd/pagination';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { ApiError } from '../../../core/api/api-error';
import { Paged } from '../../../core/api/paging';
import { BUSINESS_TYPE_LABELS, Quote, QuoteStatus } from '../../../core/api/quote.models';
import { QuotesApi } from '../../../core/api/quotes-api';
import { ErrorBanner } from '../../../shared/error-banner';
import { MoneyPipe } from '../../../shared/money.pipe';
import { StatusBadge } from '../../../shared/status-badge';

const PAGE_SIZE = 10;

@Component({
  selector: 'app-quote-list',
  imports: [
    ReactiveFormsModule, RouterLink, MoneyPipe, StatusBadge, ErrorBanner,
    NzTableModule, NzInputModule, NzIconModule, NzButtonModule, NzSelectModule, NzPaginationModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="page-head">
      @if (reviewQueue()) {
        <h1 class="page-title">Review Queue</h1>
        <p class="page-sub">Quotes that met a review condition. A second agent (not the creator) must approve or reject them before a policy can be issued.</p>
      } @else {
        <h1 class="page-title">Quote Register</h1>
        <p class="page-sub">Every priced quote with its status. Open a quote to issue it as a policy or to record a review decision.</p>
      }
    </header>

    <app-error-banner [error]="error()" (retry)="search(page()?.page ?? 1)" />

    <section class="surface" aria-label="Quotes">
      <form class="surface-bar" [formGroup]="filters" (ngSubmit)="search(1)" role="search">
        <div class="search">
          <nz-input-wrapper>
            <nz-icon nzInputPrefix nzType="search" class="muted" />
            <input nz-input type="search" formControlName="search" placeholder="Search quote number or business name…"
              aria-label="Search quotes by quote number or business name" />
          </nz-input-wrapper>
          <button nz-button type="submit">Search</button>
        </div>
        <label class="status">Status
          <nz-select formControlName="status" (ngModelChange)="statusChanged($event)" aria-label="Filter quotes by status">
            <nz-option nzValue="" nzLabel="All" />
            @for (s of statuses; track s.value) {
              <nz-option [nzValue]="s.value" [nzLabel]="s.label" />
            }
          </nz-select>
        </label>
      </form>

      @if (page(); as p) {
        @if (p.items.length) {
          <nz-table #table [nzData]="p.items" [nzFrontPagination]="false" [nzShowPagination]="false" [nzLoading]="loading()"
            nzSize="middle" [nzScroll]="{ x: '900px' }">
            <thead>
              <tr>
                <th>Quote No.</th><th>Business</th><th class="num">Insured value</th><th class="num">Annual premium</th>
                <th>Valid until</th><th>Created by</th><th>Status</th>
              </tr>
            </thead>
            <tbody>
              @for (q of table.data; track q.id) {
                <tr class="clickable" (click)="open(q.id)">
                  <td><a class="mono id" [routerLink]="['/quotes', q.id]" (click)="$event.stopPropagation()">{{ q.quoteNumber }}</a></td>
                  <td><span class="name">{{ q.businessName }}</span><br /><span class="sub">{{ labels[q.businessType] }}</span></td>
                  <td class="num">{{ q.insuredValue | money }}</td>
                  <td class="num strong">{{ q.annualPremium | money }}</td>
                  <td class="mono small">{{ q.validUntil }}</td>
                  <td class="small">{{ q.createdBy }}</td>
                  <td><app-status-badge [status]="q.status" /></td>
                </tr>
              }
            </tbody>
          </nz-table>
          <footer class="surface-foot">
            <span class="mono">{{ p.totalCount }} {{ p.totalCount === 1 ? 'quote' : 'quotes' }}</span>
            <nz-pagination nzSize="small" [nzPageIndex]="p.page" [nzPageSize]="p.pageSize" [nzTotal]="p.totalCount"
              (nzPageIndexChange)="search($event)" />
          </footer>
        } @else {
          <div class="empty">
            <p class="empty-title">{{ reviewQueue() ? 'Nothing waiting for review.' : 'No quotes match these filters.' }}</p>
            <p>Price a new quote to get started.</p>
            <a nz-button nzType="primary" routerLink="/quotes/new">Price New Quote</a>
          </div>
        }
      }
    </section>
  `,
  styles: `
    .search { display: flex; gap: 0.5rem; flex: 1; min-width: 260px; max-width: 30rem; }
    .search nz-input-wrapper { flex: 1; }
    .status { display: inline-flex; align-items: center; gap: 0.5rem; font-size: 0.75rem; color: #475569; }
    .status nz-select { width: 10rem; }
    .clickable { cursor: pointer; }
    .id { font-size: 0.75rem; font-weight: 500; }
    .name { font-weight: 500; }
    .sub, .small { font-size: 0.75rem; color: var(--muted); }
    .num { font-size: 0.75rem; }
    .strong { font-weight: 500; }
    .surface-foot { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.75rem;
      padding: 0.75rem 1.25rem; border-top: 1px solid var(--border); font-size: 0.75rem; color: #475569; }
    .empty-title { margin: 0; font-weight: 500; color: var(--text); }
    .empty p + p { margin: 0.25rem 0 1rem; font-size: 0.75rem; }
  `,
})
export class QuoteList {
  private readonly api = inject(QuotesApi);
  private readonly router = inject(Router);

  /** `?status=` query parameter; the Review Queue is this list filtered to PendingReview. */
  readonly status = input<string | undefined>();
  readonly reviewQueue = computed(() => this.status() === 'PendingReview');

  readonly labels = BUSINESS_TYPE_LABELS;
  readonly statuses: { value: QuoteStatus; label: string }[] = [
    { value: 'Valid', label: 'Valid' },
    { value: 'PendingReview', label: 'Pending review' },
    { value: 'Approved', label: 'Approved' },
    { value: 'Rejected', label: 'Rejected' },
    { value: 'Expired', label: 'Expired' },
    { value: 'Issued', label: 'Issued' },
  ];

  readonly filters = new FormGroup({
    search: new FormControl('', { nonNullable: true }),
    status: new FormControl<QuoteStatus | ''>('', { nonNullable: true }),
  });

  readonly page = signal<Paged<Quote> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<ApiError | null>(null);

  constructor() {
    effect(() => {
      const status = (this.status() ?? '') as QuoteStatus | '';
      untracked(() => {
        this.filters.controls.status.setValue(status, { emitEvent: false });
        this.search(1);
      });
    });
  }

  open(id: string): void {
    this.router.navigate(['/quotes', id]);
  }

  /** Keep the URL in step with the status filter, so the sidebar shows Quotes or Review Queue correctly. */
  statusChanged(status: QuoteStatus | ''): void {
    this.router.navigate(['/quotes'], { queryParams: status ? { status } : {} });
  }

  search(page: number): void {
    this.error.set(null);
    this.loading.set(true);
    const { search, status } = this.filters.getRawValue();
    this.api.list({ search: search.trim(), status, page, pageSize: PAGE_SIZE }).subscribe({
      next: (result) => {
        this.page.set(result);
        this.loading.set(false);
      },
      error: (e: ApiError) => {
        this.error.set(e);
        this.loading.set(false);
      },
    });
  }
}
