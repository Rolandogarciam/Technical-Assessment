import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AgentStore } from '../../../core/agent/agent-store';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { Policy } from '../../../core/api/policy.models';
import { POLICY, problem } from '../../../testing/fixtures';
import { EndorseForm } from './endorse-form';

describe('EndorseForm', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [EndorseForm],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    TestBed.inject(AgentStore).set('maria.lopez');
    const fixture = TestBed.createComponent(EndorseForm);
    fixture.componentRef.setInput('policy', POLICY);
    fixture.detectChanges();
    const el = fixture.nativeElement as HTMLElement;
    fixture.componentInstance.form.setValue({ newInsuredValue: 800000, effectiveDate: '2027-06-10', reason: 'New kitchen' });
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    return { fixture, el, http: TestBed.inject(HttpTestingController) };
  }

  it('posts the endorsement and emits the updated policy', async () => {
    const { fixture, http } = await render();
    let emitted: Policy | undefined;
    fixture.componentInstance.endorsed.subscribe((p) => (emitted = p));

    const req = http.expectOne('/api/policies/p1/endorsements');
    expect(req.request.body).toEqual({ newInsuredValue: 800000, effectiveDate: '2027-06-10', reason: 'New kitchen' });
    const updated = { ...POLICY, annualPremiumInForce: 2992 };
    req.flush(updated, { status: 201, statusText: 'Created' });

    expect(emitted).toEqual(updated);
    expect(fixture.componentInstance.form.value.reason).toBe('');
  });

  it('shows an effectiveDate error under its input', async () => {
    const { fixture, http, el } = await render();
    const p = problem(400, 'VALIDATION_FAILED', [
      { field: 'effectiveDate', code: 'EFFECTIVE_DATE_OUTSIDE_TERM', message: 'Effective date must be within the policy term (2026-12-10 to 2027-12-09).' },
    ]);
    http.expectOne('/api/policies/p1/endorsements').flush(p.body, p.opts);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#endorse-effectiveDate-error')?.textContent).toContain('within the policy term');
    expect(el.querySelector('#endorse-effectiveDate')?.getAttribute('aria-invalid')).toBe('true');
    expect(el.querySelector('[role=alert]')).toBeNull();
  });

  it('shows ENDORSEMENT_NO_CHANGE as a banner', async () => {
    const { fixture, http, el } = await render();
    const p = problem(422, 'ENDORSEMENT_NO_CHANGE', [], 'Policy P-2026-000001 is already insured for 800,000.00.');
    http.expectOne('/api/policies/p1/endorsements').flush(p.body, p.opts);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('already insured');
  });
});
