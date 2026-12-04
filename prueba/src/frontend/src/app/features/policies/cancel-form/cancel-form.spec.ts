import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AgentStore } from '../../../core/agent/agent-store';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { Policy } from '../../../core/api/policy.models';
import { POLICY, problem } from '../../../testing/fixtures';
import { CancelForm } from './cancel-form';

describe('CancelForm', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [CancelForm],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    TestBed.inject(AgentStore).set('maria.lopez');
    const fixture = TestBed.createComponent(CancelForm);
    fixture.componentRef.setInput('policy', POLICY);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({ effectiveDate: '2027-06-10', reason: 'Business closed' });
    const el = fixture.nativeElement as HTMLElement;
    const http = TestBed.inject(HttpTestingController);
    const submit = async () => {
      el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
      fixture.detectChanges();
      await fixture.whenStable();
    };
    return { fixture, el, http, submit };
  }

  it('asks for confirmation before sending, then emits the cancelled policy', async () => {
    const { fixture, el, http, submit } = await render();
    let emitted: Policy | undefined;
    fixture.componentInstance.cancelled.subscribe((p) => (emitted = p));

    await submit();
    http.expectNone('/api/policies/p1/cancellation');
    expect(el.textContent).toContain('This cannot be undone');

    await submit();
    const req = http.expectOne('/api/policies/p1/cancellation');
    expect(req.request.body).toEqual({ effectiveDate: '2027-06-10', reason: 'Business closed' });
    const cancelled = { ...POLICY, status: 'Cancelled' as const, annualPremiumInForce: 0 };
    req.flush(cancelled, { status: 201, statusText: 'Created' });
    expect(emitted).toEqual(cancelled);
  });

  it('shows an effectiveDate error inline after a rejected confirmation', async () => {
    const { fixture, el, http, submit } = await render();
    await submit();
    await submit();
    const p = problem(400, 'VALIDATION_FAILED', [{ field: 'effectiveDate', code: 'EFFECTIVE_DATE_IN_PAST', message: 'Effective date must be today (2026-12-04) or later.' }]);
    http.expectOne('/api/policies/p1/cancellation').flush(p.body, p.opts);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#cancel-effectiveDate-error')?.textContent).toContain('today (2026-12-04) or later');
    expect(el.textContent).not.toContain('This cannot be undone');
  });
});
