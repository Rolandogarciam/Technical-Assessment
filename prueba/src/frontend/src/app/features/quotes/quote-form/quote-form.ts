import { ChangeDetectionStrategy, Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzSelectModule } from 'ng-zorro-antd/select';
import { ApiError } from '../../../core/api/api-error';
import { BusinessType, BusinessTypeCode, Quote, ReviewRules, StartDateWindow } from '../../../core/api/quote.models';
import { QuotesApi } from '../../../core/api/quotes-api';
import { AgentStore } from '../../../core/agent/agent-store';
import { QuoteCard } from '../../../shared/quote-card';
import { ErrorBanner } from '../../../shared/error-banner';
import { DateField } from '../../../shared/date-field';
import { QuoteTutorial } from '../quote-tutorial/quote-tutorial';

const TUTORIAL_KEY = 'northgate.quoteTutorialSeen';

function firstVisit(): boolean {
  try {
    if (localStorage.getItem(TUTORIAL_KEY)) return false;
    localStorage.setItem(TUTORIAL_KEY, '1');
    return true;
  } catch {
    return false;
  }
}

type Field = 'businessName' | 'businessType' | 'insuredValue' | 'startDate';
const FIELDS: readonly Field[] = ['businessName', 'businessType', 'insuredValue', 'startDate'];

@Component({
  selector: 'app-quote-form',
  imports: [ReactiveFormsModule, ErrorBanner, QuoteCard, RouterLink, NzInputModule, NzSelectModule, NzButtonModule, NzIconModule, DateField, QuoteTutorial],
  templateUrl: './quote-form.html',
  styleUrl: './quote-form.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class QuoteForm implements OnInit {
  private readonly api = inject(QuotesApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly agents = inject(AgentStore);

  // No client-side business rules: the API is the single source of truth for validation and pricing.
  readonly form = new FormGroup({
    businessName: new FormControl<string | null>(null),
    businessType: new FormControl<BusinessTypeCode | null>(null),
    insuredValue: new FormControl<number | null>(null),
    startDate: new FormControl<string | null>(null),
  });

  /** The "How it works" popup opens by itself on the agent's first visit, and from the header button after that. */
  readonly tutorialOpen = signal(firstVisit());
  readonly businessTypes = signal<BusinessType[]>([]);
  readonly typeOptions = computed(() =>
    this.businessTypes().map((t) => ({ value: t.code, label: `${t.label} — ${t.ratePerThousand.toFixed(2)} per 1,000` })),
  );
  readonly reviewRules = signal<ReviewRules | null>(null);
  /** Limits the start-date picker; the API still validates. Without it the picker is open and the API decides. */
  readonly startWindow = signal<StartDateWindow | null>(null);
  readonly submitting = signal(false);
  readonly quote = signal<Quote | null>(null);
  readonly fieldErrors = signal<Partial<Record<Field, string[]>>>({});
  readonly bannerError = signal<ApiError | null>(null);

  private lastAction: () => void = () => this.loadBusinessTypes();

  ngOnInit(): void {
    this.loadBusinessTypes();
    this.api.reviewRules().subscribe({ next: (r) => this.reviewRules.set(r), error: () => this.reviewRules.set(null) });
    this.api.startDateWindow().subscribe({ next: (w) => this.startWindow.set(w), error: () => this.startWindow.set(null) });
    for (const field of FIELDS) {
      const control: AbstractControl = this.form.controls[field];
      control.valueChanges
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe(() => this.clearFieldError(field));
    }
  }

  errorsFor(field: Field): string[] {
    return this.fieldErrors()[field] ?? [];
  }

  submit(): void {
    this.lastAction = () => this.submit();
    this.submitting.set(true);
    this.bannerError.set(null);
    this.fieldErrors.set({});

    const value = this.form.getRawValue();
    this.api
      .create({
        businessName: value.businessName,
        businessType: value.businessType,
        insuredValue: value.insuredValue,
        startDate: value.startDate || null,
      })
      .subscribe({
        next: (quote) => {
          this.quote.set(quote);
          this.submitting.set(false);
        },
        error: (error: unknown) => {
          this.showError(error);
          this.submitting.set(false);
        },
      });
  }

  retry(): void {
    this.lastAction();
  }

  newQuote(): void {
    this.quote.set(null);
    this.form.reset();
  }

  private loadBusinessTypes(): void {
    this.lastAction = () => this.loadBusinessTypes();
    this.bannerError.set(null);
    this.api.businessTypes().subscribe({
      next: (types) => this.businessTypes.set(types),
      error: (error: unknown) => this.showError(error),
    });
  }

  private showError(error: unknown): void {
    if (!(error instanceof ApiError)) {
      this.bannerError.set(
        new ApiError('unavailable', 0, 'CLIENT_ERROR', 'Something went wrong.', 'Please try again.'),
      );
      return;
    }

    const byField: Partial<Record<Field, string[]>> = {};
    for (const field of FIELDS) {
      const messages = error.messagesFor(field);
      if (messages.length) {
        byField[field] = messages;
        const control: AbstractControl = this.form.controls[field];
        control.setErrors({ server: messages }, { emitEvent: false });
        control.markAsTouched();
      }
    }
    this.fieldErrors.set(byField);

    const allFieldErrorsShown = error.fieldErrors.length > 0 && error.fieldErrors.every((e) => FIELDS.includes(e.field as Field));
    this.bannerError.set(allFieldErrorsShown ? null : error);
  }

  private clearFieldError(field: Field): void {
    if (!this.fieldErrors()[field]) return;
    this.fieldErrors.update(({ [field]: _, ...rest }) => rest);
  }
}
