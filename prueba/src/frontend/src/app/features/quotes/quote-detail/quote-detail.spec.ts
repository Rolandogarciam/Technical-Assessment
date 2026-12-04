import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { AgentStore } from '../../../core/agent/agent-store';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { PENDING_QUOTE, POLICY, QUOTE, problem } from '../../../testing/fixtures';
import { QuoteDetail } from './quote-detail';

describe('QuoteDetail', () => {
  let fixture: ComponentFixture<QuoteDetail>;
  let http: HttpTestingController;
  let el: HTMLElement;

  async function setup(quote = QUOTE) {
    await TestBed.configureTestingModule({
      imports: [QuoteDetail],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    TestBed.inject(AgentStore).set('maria.lopez');
    fixture = TestBed.createComponent(QuoteDetail);
    fixture.componentRef.setInput('id', 'q1');
    http = TestBed.inject(HttpTestingController);
    el = fixture.nativeElement;
    fixture.detectChanges();
    http.expectOne('/api/quotes/q1').flush(quote);
    fixture.detectChanges();
    await fixture.whenStable();
  }

  const issueButton = () => Array.from(el.querySelectorAll('button')).find((b) => b.textContent?.includes('Issue policy'));

  it('issues a valid quote and navigates to the policy', async () => {
    await setup();
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    issueButton()!.click();
    const req = http.expectOne('/api/quotes/q1/issue');
    expect(req.request.body).toEqual({ reason: null });
    req.flush(POLICY, { status: 201, statusText: 'Created' });

    expect(navigate).toHaveBeenCalledWith(['/policies', 'p1']);
  });

  it('shows QUOTE_EXPIRED as a banner and reloads the quote', async () => {
    await setup();
    issueButton()!.click();
    const p = problem(422, 'QUOTE_EXPIRED', [], 'Quote Q-2026-000001 was valid until 2027-01-03.');
    http.expectOne('/api/quotes/q1/issue').flush(p.body, p.opts);
    http.expectOne('/api/quotes/q1').flush({ ...QUOTE, status: 'Expired' });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('was valid until 2027-01-03');
    expect(issueButton()).toBeUndefined();
    expect(el.textContent).toContain('cannot be issued');
  });

  it('shows a reason field error inline', async () => {
    await setup();
    issueButton()!.click();
    const p = problem(400, 'VALIDATION_FAILED', [{ field: 'reason', code: 'REASON_LENGTH', message: 'Reason must be between 3 and 300 characters.' }]);
    http.expectOne('/api/quotes/q1/issue').flush(p.body, p.opts);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#issue-reason-error')?.textContent).toContain('between 3 and 300');
    expect(el.querySelector('[role=alert]')).toBeNull();
  });

  it('links an issued quote to its policy instead of offering issue', async () => {
    await setup({ ...QUOTE, status: 'Issued', policyId: 'p1', policyNumber: 'P-2026-000001' });

    expect(issueButton()).toBeUndefined();
    expect(el.querySelector('a[href="/policies/p1"]')?.textContent).toContain('P-2026-000001');
  });

  it('shows review reasons and the review panel instead of issue for a pending quote', async () => {
    await setup(PENDING_QUOTE);

    expect(issueButton()).toBeUndefined();
    expect(el.querySelector('#review-box')?.textContent).toContain('HAZARDOUS_TRADE');
    expect(el.querySelector('#review-heading')).not.toBeNull();
  });

  it('explains why a rejected quote cannot be issued', async () => {
    await setup({ ...PENDING_QUOTE, status: 'Rejected', review: { ...PENDING_QUOTE.review, decision: 'Rejected', reviewedBy: 'ana.garcia',
      reviewedAt: '2026-12-04T11:00:00Z', notes: 'No fire protection' } });

    expect(issueButton()).toBeUndefined();
    expect(el.querySelector('#rejected-notice')).not.toBeNull();
    expect(el.querySelector('#review-box')?.textContent).toContain('No fire protection');
  });
});
