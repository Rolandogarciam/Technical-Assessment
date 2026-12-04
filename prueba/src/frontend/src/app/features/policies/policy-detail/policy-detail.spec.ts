import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { POLICY, problem } from '../../../testing/fixtures';
import { PolicyDetail } from './policy-detail';

describe('PolicyDetail', () => {
  async function render(id = 'p1') {
    await TestBed.configureTestingModule({
      imports: [PolicyDetail],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    const fixture = TestBed.createComponent(PolicyDetail);
    fixture.componentRef.setInput('id', id);
    fixture.detectChanges();
    return { fixture, http: TestBed.inject(HttpTestingController), el: fixture.nativeElement as HTMLElement };
  }

  it('shows the policy summary and its issue movement with who, when and why', async () => {
    const { fixture, http, el } = await render();
    http.expectOne('/api/policies/p1').flush(POLICY);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#policy-heading')?.textContent).toContain('P-2026-000001');
    expect(el.textContent).toContain('€2,244.00');
    const cells = Array.from(el.querySelectorAll('#movements-table tbody tr td')).map((td) => td.textContent?.trim());
    expect(cells).toEqual(['1', 'Issue', '2026-12-10', '365/365', '€2,244.00', '€2,244.00', 'maria.lopez', '2026-12-04 10:00', 'Policy issued from quote Q-2026-000001']);
  });

  it('shows versions and movements of an endorsed policy with the premium in force', async () => {
    const endorsed = {
      ...POLICY,
      annualPremiumInForce: 2992,
      insuredValue: 800000,
      netPremium: 2619.02,
      versions: [
        ...POLICY.versions,
        { versionNumber: 2, type: 'Endorsement' as const, effectiveDate: '2027-06-10', insuredValue: 800000, annualPremium: 2992,
          recordedAt: '2026-12-04T11:00:00Z', recordedBy: 'juan.perez', reason: 'New kitchen' },
      ],
      movements: [
        ...POLICY.movements,
        { sequence: 2, type: 'Endorsement' as const, effectiveDate: '2027-06-10', daysRemaining: 183, totalTermDays: 365, annualPremiumBefore: 2244,
          annualPremiumAfter: 2992, amount: -443.21, runningNetPremium: 1800.79, performedBy: 'juan.perez', performedAt: '2026-12-04T11:00:00Z', reason: 'New kitchen' },
      ],
    };
    const { fixture, http, el } = await render();
    http.expectOne('/api/policies/p1').flush(endorsed);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelectorAll('#versions-table tbody tr').length).toBe(2);
    expect(el.querySelectorAll('#movements-table tbody tr').length).toBe(2);
    expect(el.querySelector('#versions-table tbody tr:last-child')?.textContent).toContain('current');
    expect(el.querySelector('.figures .big')?.textContent).toContain('€2,992.00');
    const amount = el.querySelector('#movements-table tbody tr:last-child td:nth-child(5)')!;
    expect(amount.classList.contains('negative')).toBe(true);
    expect(amount.textContent?.trim()).toBe('-€443.21');
  });

  it('shows POLICY_NOT_FOUND', async () => {
    const { fixture, http, el } = await render('nope');
    const p = problem(404, 'POLICY_NOT_FOUND', [], "No policy has id 'nope'.");
    http.expectOne('/api/policies/nope').flush(p.body, p.opts);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')?.textContent).toContain("No policy has id 'nope'.");
  });
});
