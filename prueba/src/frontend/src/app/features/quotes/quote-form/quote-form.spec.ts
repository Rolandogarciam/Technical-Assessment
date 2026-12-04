import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { apiErrorInterceptor } from '../../../core/api/api-error.interceptor';
import { provideRouter } from '@angular/router';
import { AgentStore } from '../../../core/agent/agent-store';
import { QUOTE } from '../../../testing/fixtures';
import { QuoteForm } from './quote-form';

const TYPES = [
  { code: 'Office', label: 'Office', ratePerThousand: 1.2 },
  { code: 'Restaurant', label: 'Restaurant', ratePerThousand: 3.4 },
];

const WINDOW = { today: '2026-12-04', earliest: '2026-12-04', latest: '2027-02-02' };

describe('QuoteForm', () => {
  let fixture: ComponentFixture<QuoteForm>;
  let http: HttpTestingController;
  let el: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [QuoteForm],
      providers: [provideHttpClient(withInterceptors([apiErrorInterceptor])), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();

    TestBed.inject(AgentStore).set('maria.lopez');
    localStorage.setItem('northgate.quoteTutorialSeen', '1');
    fixture = TestBed.createComponent(QuoteForm);
    http = TestBed.inject(HttpTestingController);
    el = fixture.nativeElement;
    fixture.detectChanges();
    http.expectOne('/api/rating/business-types').flush(TYPES);
    http.expectOne('/api/rating/review-rules').flush({
      enabled: true, version: '2026-12', largeSumInsuredThreshold: 1000000, hazardousTrades: ['Restaurant', 'Workshop'], hazardousTradeThreshold: 750000,
      conditions: [{ code: 'LARGE_SUM_INSURED', description: 'Insured value above 1,000,000.00.' }],
    });
    http.expectOne('/api/rating/start-date-window').flush(WINDOW);
    await fixture.whenStable();
  });

  afterEach(() => http.verify());

  function fill() {
    fixture.componentInstance.form.setValue({
      businessName: 'Café Lumière',
      businessType: 'Restaurant',
      insuredValue: 600000,
      startDate: '2026-12-10',
    });
  }

  async function submit() {
    el.querySelector<HTMLButtonElement>('button[type=submit]')!.click();
    fixture.detectChanges();
    await fixture.whenStable();
  }

  it('limits the start-date picker to the window the API reports', () => {
    fixture.detectChanges();
    const picker = fixture.debugElement.query((d) => d.name === 'app-date-field').componentInstance;
    expect(picker.min()).toBe('2026-12-04');
    expect(picker.max()).toBe('2027-02-02');
    expect(el.querySelector('#startDate-hint')?.textContent).toContain('2026-12-04 to 2027-02-02');
  });

  it('shows the active review rule', () => {
    fixture.detectChanges();
    expect(el.querySelector('#review-rules')?.textContent).toContain('Insured value above 1,000,000.00.');
  });

  it('loads business types and rates from the API', () => {
    const options = fixture.componentInstance.typeOptions().map((o) => o.label);
    expect(options).toContain('Restaurant — 3.40 per 1,000');
    expect(el.querySelector('nz-select#businessType, nz-select [id=businessType]')).not.toBeNull();
  });

  it('posts the form and shows the priced quote', async () => {
    fill();
    await submit();

    const req = http.expectOne('/api/quotes');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ businessName: 'Café Lumière', businessType: 'Restaurant', insuredValue: 600000, startDate: '2026-12-10' });
    req.flush(QUOTE, { status: 201, statusText: 'Created' });
    fixture.detectChanges();
    await fixture.whenStable();

    expect(el.querySelector('#result-title')?.textContent).toContain('Q-2026-000001');
    expect(el.querySelector('.premium')?.textContent).toContain('€2,244.00');
    expect(el.textContent).toContain('2027-01-03');
  });

  it('shows a startDate field error next to its input and keeps the entered values', async () => {
    fill();
    await submit();

    http.expectOne('/api/quotes').flush(
      {
        title: 'The request has invalid fields.',
        status: 400,
        code: 'VALIDATION_FAILED',
        errors: [{ field: 'startDate', code: 'START_DATE_OUT_OF_WINDOW', message: 'Start date must be between 2026-12-04 and 2027-02-02.' }],
      },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();
    await fixture.whenStable();

    const input = el.querySelector<HTMLInputElement>('#startDate')!;
    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(input.getAttribute('aria-describedby')).toBe('startDate-error');
    expect(el.querySelector('#startDate-error')?.textContent).toContain('Start date must be between 2026-12-04 and 2027-02-02.');
    expect(el.querySelector('[role=alert]')).toBeNull();
    expect(fixture.componentInstance.form.controls.businessName.value).toBe('Café Lumière');
  });

  it('clears a field error once the agent edits that field', async () => {
    fill();
    await submit();
    http.expectOne('/api/quotes').flush(
      { status: 400, code: 'VALIDATION_FAILED', title: 't', errors: [{ field: 'insuredValue', code: 'INSURED_VALUE_OUT_OF_RANGE', message: 'Out of range.' }] },
      { status: 400, statusText: 'Bad Request' },
    );
    fixture.detectChanges();

    fixture.componentInstance.form.controls.insuredValue.setValue(50000);
    fixture.detectChanges();

    expect(el.querySelector('#insuredValue-error')).toBeNull();
  });

  it('shows an unavailable banner with retry when the API cannot be reached', async () => {
    fill();
    await submit();
    http.expectOne('/api/quotes').error(new ProgressEvent('error'), { status: 0 });
    fixture.detectChanges();
    await fixture.whenStable();

    const banner = el.querySelector('[role=alert]');
    expect(banner?.textContent).toContain('The service is unavailable.');

    banner!.querySelector('button')!.click();
    http.expectOne('/api/quotes').flush(QUOTE, { status: 201, statusText: 'Created' });
    fixture.detectChanges();
    await fixture.whenStable();
    expect(el.querySelector('#result-title')?.textContent).toContain('Q-2026-000001');
  });
});

describe('QuoteForm without an agent', () => {
  it('disables submit and explains why', async () => {
    localStorage.removeItem('northgate.agent');
    await TestBed.configureTestingModule({
      imports: [QuoteForm],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    TestBed.inject(AgentStore).set('');
    const fixture = TestBed.createComponent(QuoteForm);
    fixture.detectChanges();
    TestBed.inject(HttpTestingController).expectOne('/api/rating/business-types').flush([]);
    TestBed.inject(HttpTestingController).expectOne('/api/rating/review-rules').flush({ enabled: false, conditions: [] });
    TestBed.inject(HttpTestingController).expectOne('/api/rating/start-date-window').flush(WINDOW);
    fixture.detectChanges();

    const el = fixture.nativeElement as HTMLElement;
    expect(el.querySelector<HTMLButtonElement>('button[type=submit]')!.disabled).toBe(true);
    expect(el.querySelector('#agent-needed')?.textContent).toContain('acting as');
  });
});

describe('QuoteForm tutorial', () => {
  it('opens on the first visit only', async () => {
    await TestBed.configureTestingModule({
      imports: [QuoteForm],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    localStorage.removeItem('northgate.quoteTutorialSeen');
    expect(TestBed.createComponent(QuoteForm).componentInstance.tutorialOpen()).toBe(true);
    expect(TestBed.createComponent(QuoteForm).componentInstance.tutorialOpen()).toBe(false);
  });
});
