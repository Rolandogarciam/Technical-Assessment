import { DatePipe, LowerCasePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { BUSINESS_TYPE_LABELS, Quote } from '../core/api/quote.models';
import { MoneyPipe } from './money.pipe';
import { StatusBadge } from './status-badge';

@Component({
  selector: 'app-quote-card',
  imports: [MoneyPipe, StatusBadge, DatePipe, LowerCasePipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let q = quote();
    <header class="head">
      <h2 [id]="headingId()">Quote {{ q.quoteNumber }}</h2>
      <app-status-badge [status]="q.status" />
    </header>

    <p class="premium">{{ q.annualPremium | money }} <span>annual premium</span></p>

    <dl class="details">
      <dt>Business</dt><dd>{{ q.businessName }} · {{ typeLabel() }}</dd>
      <dt>Insured value</dt><dd>{{ q.insuredValue | money }}</dd>
      <dt>Term</dt><dd>{{ q.startDate }} to {{ q.endDate }}</dd>
      <dt>Valid until</dt><dd>{{ q.validUntil }}</dd>
      <dt>Created by</dt><dd>{{ q.createdBy }}</dd>
    </dl>

    @if (q.review.required) {
      <div class="review" [class.done]="q.review.decision" id="review-box">
        <h3>Review @if (!q.review.decision) { required } @else { {{ q.review.decision | lowercase }} }</h3>
        <ul>
          @for (r of q.review.reasons; track r.code) {
            <li><strong>{{ r.code }}</strong> — {{ r.message }}</li>
          }
        </ul>
        @if (q.review.decision) {
          <p class="decided">{{ q.review.decision }} by {{ q.review.reviewedBy }} on {{ q.review.reviewedAt | date: 'yyyy-MM-dd HH:mm' : 'UTC' }} UTC: “{{ q.review.notes }}”</p>
        }
        <p class="rule">Rule version {{ q.review.ruleVersion }}</p>
      </div>
    }

    <h3>How it was calculated</h3>
    <table class="breakdown">
      <tbody>
        <tr><th scope="row">Base ({{ q.insuredValue | money }} ÷ 1,000 × {{ q.rating.ratePerThousand.toFixed(2) }})</th><td>{{ q.rating.basePremium | money }}</td></tr>
        <tr><th scope="row">Large-value loading (10% above €500,000)</th><td>{{ q.rating.largeValueLoadingApplied ? (q.rating.largeValueLoading | money) : 'Not applied' }}</td></tr>
        <tr><th scope="row">Calculated premium</th><td>{{ q.rating.calculatedPremium | money }}</td></tr>
        <tr><th scope="row">Minimum premium (€150.00)</th><td>{{ q.rating.minimumApplied ? 'Applied' : 'Not applied' }}</td></tr>
        <tr class="total"><th scope="row">Annual premium</th><td>{{ q.annualPremium | money }}</td></tr>
      </tbody>
    </table>
  `,
  styles: `
    .head { display: flex; justify-content: space-between; align-items: center; gap: 1rem; }
    h2 { margin: 0; font-size: 1.05rem; font-weight: 600; font-family: var(--font-display); }
    h3 { margin: 1.5rem 0 0.5rem; font-size: 0.875rem; font-weight: 600; color: var(--text); }
    .premium { margin: 1rem 0 1.25rem; font-family: var(--font-mono); font-size: 1.875rem; font-weight: 600; font-variant-numeric: tabular-nums; color: var(--text); }
    .premium span { font-family: var(--font-sans, inherit); font-size: 0.8125rem; font-weight: 400; color: var(--muted); margin-left: 0.25rem; }
    .details { display: grid; grid-template-columns: max-content 1fr; gap: 0.5rem 1.25rem; margin: 0; font-size: 0.875rem; }
    .details dt { color: var(--muted); font-size: 0.75rem; font-weight: 500; align-self: center; }
    .details dd { margin: 0; overflow-wrap: anywhere; color: var(--text); }
    .review { margin-top: 1.25rem; padding: 0.875rem 1rem; border-radius: 8px; background: var(--warn-bg); border: 1px solid #fde68a; font-size: 0.875rem; color: #78350f; }
    .review.done { background: var(--neutral-bg); border-color: var(--border); color: var(--text-2); }
    .review h3 { margin: 0 0 0.4rem; color: inherit; }
    .review ul { margin: 0; padding-left: 1.1rem; }
    .review strong { font-family: var(--font-mono); font-size: 0.75rem; font-weight: 500; }
    .review .decided { margin: 0.5rem 0 0; }
    .review .rule { margin: 0.4rem 0 0; font-family: var(--font-mono); font-size: 0.6875rem; opacity: 0.8; }
    .breakdown { width: 100%; border-collapse: collapse; font-size: 0.8125rem; }
    .breakdown th { text-align: left; font-weight: 400; color: var(--text-2); padding: 0.5rem 0; }
    .breakdown td { text-align: right; padding: 0.5rem 0; white-space: nowrap; font-family: var(--font-mono); font-variant-numeric: tabular-nums; }
    .breakdown tr + tr { border-top: 1px solid var(--border); }
    .breakdown .total th, .breakdown .total td { font-weight: 600; color: var(--text); }
  `,
})
export class QuoteCard {
  readonly quote = input.required<Quote>();
  readonly headingId = input('quote-heading');
  readonly typeLabel = computed(() => BUSINESS_TYPE_LABELS[this.quote().businessType] ?? this.quote().businessType);
}
