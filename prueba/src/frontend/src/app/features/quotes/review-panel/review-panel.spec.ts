import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AgentStore } from '../../../core/agent/agent-store';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { Quote } from '../../../core/api/quote.models';
import { PENDING_QUOTE, problem } from '../../../testing/fixtures';
import { ReviewPanel } from './review-panel';

describe('ReviewPanel', () => {
  async function render(agent: string) {
    await TestBed.configureTestingModule({
      imports: [ReviewPanel],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting()],
    }).compileComponents();
    TestBed.inject(AgentStore).set(agent);
    const fixture = TestBed.createComponent(ReviewPanel);
    fixture.componentRef.setInput('quote', PENDING_QUOTE);
    fixture.detectChanges();
    return { fixture, el: fixture.nativeElement as HTMLElement, http: TestBed.inject(HttpTestingController) };
  }

  it('lets another agent approve and emits the reviewed quote', async () => {
    const { fixture, el, http } = await render('ana.garcia');
    let emitted: Quote | undefined;
    fixture.componentInstance.reviewed.subscribe((q) => (emitted = q));
    fixture.componentInstance.form.setValue({ decision: 'Approve', notes: 'Sprinklers verified' });

    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    const req = http.expectOne('/api/quotes/q2/review');
    expect(req.request.body).toEqual({ decision: 'Approve', notes: 'Sprinklers verified' });
    const approved = { ...PENDING_QUOTE, status: 'Approved' as const };
    req.flush(approved);
    expect(emitted).toEqual(approved);
  });

  it('explains and blocks review by the quote creator', async () => {
    const { fixture, el } = await render('Maria.Lopez');
    fixture.detectChanges();

    expect(el.querySelector('#creator-notice')?.textContent).toContain('another agent has to review it');
    expect(el.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);
  });

  it('shows field errors inline', async () => {
    const { fixture, el, http } = await render('ana.garcia');
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    const p = problem(400, 'VALIDATION_FAILED', [
      { field: 'decision', code: 'DECISION_REQUIRED', message: 'Choose Approve or Reject.' },
      { field: 'notes', code: 'NOTES_LENGTH', message: 'Notes must be between 3 and 300 characters.' },
    ]);
    http.expectOne('/api/quotes/q2/review').flush(p.body, p.opts);
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#decision-error')?.textContent).toContain('Choose Approve or Reject.');
    expect(el.querySelector('#review-notes-error')?.textContent).toContain('between 3 and 300');
  });
});
