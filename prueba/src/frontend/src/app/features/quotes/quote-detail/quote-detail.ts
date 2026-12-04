import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AgentStore } from '../../../core/agent/agent-store';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzInputModule } from 'ng-zorro-antd/input';
import { ApiError } from '../../../core/api/api-error';
import { PoliciesApi } from '../../../core/api/policies-api';
import { Quote } from '../../../core/api/quote.models';
import { QuotesApi } from '../../../core/api/quotes-api';
import { ErrorBanner } from '../../../shared/error-banner';
import { QuoteCard } from '../../../shared/quote-card';
import { ReviewPanel } from '../review-panel/review-panel';

@Component({
  selector: 'app-quote-detail',
  imports: [ReactiveFormsModule, RouterLink, QuoteCard, ErrorBanner, ReviewPanel, NzButtonModule, NzIconModule, NzInputModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <a class="back" routerLink="/quotes"><nz-icon nzType="arrow-left" aria-hidden="true" />All quotes</a>
    <app-error-banner [error]="error()" (retry)="load()" />

    @if (quote(); as q) {
      <div class="layout">
        <section class="card" aria-labelledby="quote-heading">
          <app-quote-card [quote]="q" />
        </section>

        @if (q.status === 'PendingReview') {
          <section class="card">
            <app-review-panel [quote]="q" (reviewed)="quote.set($event)" />
          </section>
        } @else {
        <section class="card" aria-labelledby="issue-heading">
          <h2 id="issue-heading">Issue policy</h2>
          @switch (q.status) {
            @case ('Issued') {
              <p class="notice">This quote is already policy
                <a [routerLink]="['/policies', q.policyId]">{{ q.policyNumber }}</a>. A quote becomes at most one policy.</p>
            }
            @case ('Expired') {
              <p class="notice warn">This quote expired on {{ q.validUntil }} and cannot be issued. Create a new quote.</p>
            }
            @case ('Rejected') {
              <p class="notice warn" id="rejected-notice">This quote was rejected in review and cannot be issued.</p>
            }
            @default {
              <p class="lead">The policy takes this quote's annual premium and term.</p>
              <div class="field">
                <label for="issue-reason">Reason (optional)</label>
                <textarea nz-input id="issue-reason" rows="2" [formControl]="reason"
                  [nzStatus]="reasonErrors().length ? 'error' : ''"
                  [attr.aria-invalid]="reasonErrors().length > 0"
                  [attr.aria-describedby]="reasonErrors().length ? 'issue-reason-error' : 'issue-reason-hint'"></textarea>
                <p class="hint" id="issue-reason-hint">Defaults to "Policy issued from quote {{ q.quoteNumber }}".</p>
                @if (reasonErrors().length) {
                  <p class="error" id="issue-reason-error">{{ reasonErrors().join(' ') }}</p>
                }
              </div>
              @if (!agents.hasAgent()) {
                <p class="notice warn">Choose who you are acting as (bottom of the sidebar) before issuing.</p>
              }
              <button nz-button nzType="primary" nzBlock type="button" (click)="issue(q)" [nzLoading]="issuing()" [disabled]="issuing() || !agents.hasAgent()">
                {{ issuing() ? 'Issuing…' : 'Issue policy' }}
              </button>
            }
          }
        </section>
        }
      </div>
    }
  `,
  styles: `
    .layout { display: grid; gap: 1.5rem; grid-template-columns: minmax(0, 1fr); }
    @media (min-width: 960px) { .layout { grid-template-columns: minmax(0, 3fr) minmax(0, 2fr); align-items: start; } }
    h2 { margin: 0 0 0.75rem; font-size: 1.05rem; font-weight: 600; }
    .back { display: inline-flex; align-items: center; gap: 0.4rem; margin-bottom: 1rem; font-size: 0.8125rem; font-weight: 500; }
    .lead { margin: 0 0 1rem; font-size: 0.875rem; color: var(--text-2); }
    .notice { margin-top: 0; }
  `,
})
export class QuoteDetail implements OnInit {
  private readonly quotes = inject(QuotesApi);
  private readonly policies = inject(PoliciesApi);
  private readonly router = inject(Router);
  protected readonly agents = inject(AgentStore);

  readonly id = input.required<string>();
  readonly quote = signal<Quote | null>(null);
  readonly error = signal<ApiError | null>(null);
  readonly issuing = signal(false);
  readonly reasonErrors = signal<string[]>([]);
  readonly reason = new FormControl('', { nonNullable: true });

  ngOnInit(): void {
    this.load();
  }

  load(keepError = false): void {
    if (!keepError) this.error.set(null);
    this.quotes.get(this.id()).subscribe({
      next: (q) => this.quote.set(q),
      error: (e: ApiError) => this.error.set(e),
    });
  }

  issue(quote: Quote): void {
    this.issuing.set(true);
    this.error.set(null);
    this.reasonErrors.set([]);
    this.policies.issue(quote.id, this.reason.value.trim() || null).subscribe({
      next: (policy) => this.router.navigate(['/policies', policy.id]),
      error: (e: ApiError) => {
        this.issuing.set(false);
        const reasonMessages = e.messagesFor('reason');
        this.reasonErrors.set(reasonMessages);
        if (!reasonMessages.length || e.fieldErrors.length > reasonMessages.length) this.error.set(e);
        if (['QUOTE_ALREADY_ISSUED', 'QUOTE_EXPIRED', 'QUOTE_REVIEW_PENDING', 'QUOTE_REJECTED'].includes(e.code)) this.load(true);
      },
    });
  }
}
