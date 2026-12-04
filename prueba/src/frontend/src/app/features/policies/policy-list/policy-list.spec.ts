import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { PolicySummary } from '../../../core/api/policy.models';
import { PolicyList } from './policy-list';

const ROW: PolicySummary = {
  id: 'p1', policyNumber: 'P-2026-000001', businessName: 'Café Lumière', businessType: 'Restaurant', startDate: '2026-12-10',
  endDate: '2027-12-09', status: 'Active', insuredValue: 600000, annualPremiumInForce: 2244, issuedAt: '2026-12-04T10:00:00Z',
};

describe('PolicyList', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [PolicyList],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(PolicyList);
    fixture.detectChanges();
    return { fixture, http: TestBed.inject(HttpTestingController), el: fixture.nativeElement as HTMLElement };
  }

  it('loads the first page and links each policy', async () => {
    const { fixture, http, el } = await render();
    http.expectOne((r) => r.url === '/api/policies' && r.params.get('page') === '1').flush({ items: [ROW], page: 1, pageSize: 10, totalCount: 1, totalPages: 1 });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('a[href="/policies/p1"]')?.textContent).toBe('P-2026-000001');
    expect(el.textContent).toContain('€2,244.00');
  });

  it('sends search and status, and shows an empty state', async () => {
    const { fixture, http, el } = await render();
    http.expectOne('/api/policies?page=1&pageSize=10').flush({ items: [ROW], page: 1, pageSize: 10, totalCount: 1, totalPages: 1 });

    fixture.componentInstance.filters.setValue({ search: ' ruiz ', status: 'Cancelled' });
    el.querySelector<HTMLButtonElement>('form button[type=submit]')!.click();
    const req = http.expectOne((r) => r.url === '/api/policies');
    expect(req.request.params.get('search')).toBe('ruiz');
    expect(req.request.params.get('status')).toBe('Cancelled');
    expect(req.request.params.get('page')).toBe('1');
    req.flush({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 1 });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#no-policies')?.textContent).toContain('No policies match');
  });

  it('filters by the status the agent clicks, not the previous one', async () => {
    const { fixture, http, el } = await render();
    http.expectOne('/api/policies?page=1&pageSize=10').flush({ items: [ROW], page: 1, pageSize: 10, totalCount: 1, totalPages: 1 });
    fixture.detectChanges();
    await fixture.whenStable();

    const option = (label: string) =>
      Array.from(el.querySelectorAll<HTMLElement>('nz-segmented label')).find((l) => l.textContent?.trim() === label)!;

    for (const [label, expected] of [['Cancelled', 'Cancelled'], ['Expired', 'Expired'], ['All', null]] as const) {
      option(label).click();
      fixture.detectChanges();
      const req = http.expectOne((r) => r.url === '/api/policies');
      expect(req.request.params.get('status')).toBe(expected);
      req.flush({ items: [], page: 1, pageSize: 10, totalCount: 0, totalPages: 1 });
      fixture.detectChanges();
      await fixture.whenStable();
    }
  });
});
