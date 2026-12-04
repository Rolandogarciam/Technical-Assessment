import { ChangeDetectionStrategy, Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzPaginationModule } from 'ng-zorro-antd/pagination';
import { NzSegmentedModule, NzSegmentedOption } from 'ng-zorro-antd/segmented';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { NzTableModule } from 'ng-zorro-antd/table';
import { ApiError } from '../../../core/api/api-error';
import { Paged } from '../../../core/api/paging';
import { PoliciesApi } from '../../../core/api/policies-api';
import { PolicyStatus, PolicySummary } from '../../../core/api/policy.models';
import { BUSINESS_TYPE_LABELS } from '../../../core/api/quote.models';
import { ErrorBanner } from '../../../shared/error-banner';
import { MoneyPipe } from '../../../shared/money.pipe';
import { StatusBadge } from '../../../shared/status-badge';

@Component({
  selector: 'app-policy-list',
  imports: [
    ReactiveFormsModule, FormsModule, RouterLink, MoneyPipe, StatusBadge, ErrorBanner,
    NzTableModule, NzInputModule, NzIconModule, NzButtonModule, NzSegmentedModule, NzSelectModule, NzPaginationModule,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <header class="page-head">
      <h1 class="page-title">Policy Register</h1>
      <p class="page-sub">Search small business policies by policy number or business name, filter by status, and open a policy to see its versions and premium movements.</p>
    </header>

    <app-error-banner [error]="error()" (retry)="search(page()?.page ?? 1)" />

    <section class="surface" aria-label="Policies">
      <form class="surface-bar" [formGroup]="filters" (ngSubmit)="search(1)" role="search">
        <div class="search">
          <nz-input-wrapper>
            <nz-icon nzInputPrefix nzType="search" class="muted" />
            <input nz-input type="search" formControlName="search" placeholder="Search policy number or business name…"
              aria-label="Search policies by policy number or business name" />
          </nz-input-wrapper>
          <button nz-button type="submit">Search</button>
        </div>
        <div class="tools">
          <nz-segmented [nzOptions]="statusOptions" formControlName="status" (nzValueChange)="statusChanged($event)"
            aria-label="Filter policies by status" />
          <label class="rows">Rows
            <nz-select nzSize="small" [ngModel]="pageSize()" [ngModelOptions]="{ standalone: true }"
              (ngModelChange)="pageSize.set($event); search(1)" aria-label="Rows per page">
              @for (n of sizes; track n) {
                <nz-option [nzValue]="n" [nzLabel]="'' + n" />
              }
            </nz-select>
          </label>
        </div>
      </form>

      @if (page(); as p) {
        @if (p.items.length) {
          <nz-table #table [nzData]="p.items" [nzFrontPagination]="false" [nzShowPagination]="false" [nzLoading]="loading()"
            nzSize="middle" [nzScroll]="{ x: '960px' }">
            <thead>
              <tr>
                <th>Policy No.</th><th>Business</th><th>Type</th><th class="num">Insured value</th><th>Term</th>
                <th class="num">Premium in force</th><th>Status</th>
              </tr>
            </thead>
            <tbody>
              @for (row of table.data; track row.id) {
                <tr class="clickable" (click)="open(row.id)">
                  <td><a class="mono id" [routerLink]="['/policies', row.id]" (click)="$event.stopPropagation()">{{ row.policyNumber }}</a></td>
                  <td class="name">{{ row.businessName }}</td>
                  <td>{{ labels[row.businessType] }}</td>
                  <td class="num">{{ row.insuredValue | money }}</td>
                  <td class="mono term">{{ row.startDate }} → {{ row.endDate }}</td>
                  <td class="num strong">{{ row.annualPremiumInForce | money }}</td>
                  <td><app-status-badge [status]="row.status" /></td>
                </tr>
              }
            </tbody>
          </nz-table>
          <footer class="surface-foot">
            <span class="mono">Showing {{ range() }} of {{ p.totalCount }} {{ p.totalCount === 1 ? 'policy' : 'policies' }}</span>
            <nz-pagination nzSize="small" [nzPageIndex]="p.page" [nzPageSize]="p.pageSize" [nzTotal]="p.totalCount"
              (nzPageIndexChange)="search($event)" />
          </footer>
        } @else {
          <div class="empty" id="no-policies">
            <p class="empty-title">No policies match these filters.</p>
            <p>Adjust your search or status filter, or price a new quote to issue a policy.</p>
            <a nz-button nzType="primary" routerLink="/quotes/new">Price New Quote</a>
          </div>
        }
      }
    </section>
  `,
  styles: `
    .search { display: flex; gap: 0.5rem; flex: 1; min-width: 260px; max-width: 30rem; }
    .search nz-input-wrapper { flex: 1; }
    .tools { display: flex; flex-wrap: wrap; align-items: center; gap: 0.75rem; }
    .rows { display: inline-flex; align-items: center; gap: 0.5rem; font-size: 0.75rem; color: #475569; white-space: nowrap; }
    .rows nz-select { width: 4.5rem; }
    .clickable { cursor: pointer; }
    .id { font-size: 0.75rem; font-weight: 500; }
    .name { font-weight: 500; }
    .term { font-size: 0.75rem; color: #475569; }
    .num { font-size: 0.75rem; }
    .strong { font-weight: 500; }
    .surface-foot { display: flex; flex-wrap: wrap; align-items: center; justify-content: space-between; gap: 0.75rem;
      padding: 0.75rem 1.25rem; border-top: 1px solid var(--border); font-size: 0.75rem; color: #475569; }
    .empty-title { margin: 0; font-weight: 500; color: var(--text); }
    .empty p + p { margin: 0.25rem 0 1rem; font-size: 0.75rem; }
  `,
})
export class PolicyList implements OnInit {
  private readonly api = inject(PoliciesApi);
  private readonly router = inject(Router);

  readonly labels = BUSINESS_TYPE_LABELS;
  readonly sizes = [5, 10, 20, 50];
  readonly statusOptions: NzSegmentedOption[] = [
    { label: 'All', value: '' },
    { label: 'Active', value: 'Active' },
    { label: 'Cancelled', value: 'Cancelled' },
    { label: 'Expired', value: 'Expired' },
  ];
  readonly filters = new FormGroup({
    search: new FormControl('', { nonNullable: true }),
    status: new FormControl<PolicyStatus | ''>('', { nonNullable: true }),
  });
  readonly pageSize = signal(10);
  readonly page = signal<Paged<PolicySummary> | null>(null);
  readonly loading = signal(false);
  readonly error = signal<ApiError | null>(null);
  readonly range = computed(() => {
    const p = this.page();
    if (!p || p.totalCount === 0) return '0';
    const first = (p.page - 1) * p.pageSize + 1;
    return `${first}–${Math.min(p.page * p.pageSize, p.totalCount)}`;
  });

  ngOnInit(): void {
    this.search(1);
  }

  open(id: string): void {
    this.router.navigate(['/policies', id]);
  }

  /**
   * nz-segmented emits nzValueChange before it updates the form control, so take the new value from the
   * event; reading the control here would search with the previously selected status.
   */
  statusChanged(status: string | number): void {
    this.filters.controls.status.setValue(status as PolicyStatus | '', { emitEvent: false });
    this.search(1);
  }

  search(page: number): void {
    this.error.set(null);
    this.loading.set(true);
    const { search, status } = this.filters.getRawValue();
    this.api.search({ search: search.trim(), status, page, pageSize: this.pageSize() }).subscribe({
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
