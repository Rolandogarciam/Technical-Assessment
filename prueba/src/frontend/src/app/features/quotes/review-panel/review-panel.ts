import { ChangeDetectionStrategy, Component, computed, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { NzRadioModule } from 'ng-zorro-antd/radio';
import { AgentStore } from '../../../core/agent/agent-store';
import { Quote } from '../../../core/api/quote.models';
import { QuotesApi } from '../../../core/api/quotes-api';
import { ErrorBanner } from '../../../shared/error-banner';
import { FormErrors } from '../../../shared/form-errors';

type Field = 'decision' | 'notes';

@Component({
  selector: 'app-review-panel',
  imports: [ReactiveFormsModule, ErrorBanner, NzRadioModule, NzInputModule, NzButtonModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 id="review-heading">Review quote</h2>
    <p class="lead">This quote meets a review condition. A second agent must approve it before a policy can be issued.</p>
    @if (isCreator()) {
      <p class="notice warn" id="creator-notice">You created this quote, so another agent has to review it. Switch the acting agent in the sidebar (for example to the underwriter) to review.</p>
    }
    <app-error-banner [error]="errors.banner()" (retry)="submit()" />
    <form [formGroup]="form" (ngSubmit)="submit()" novalidate aria-labelledby="review-heading">
      <fieldset class="field" [attr.aria-describedby]="errors.for('decision').length ? 'decision-error' : null">
        <legend>Decision</legend>
        <nz-radio-group formControlName="decision" nzButtonStyle="solid">
          <label nz-radio-button nzValue="Approve">Approve</label>
          <label nz-radio-button nzValue="Reject">Reject</label>
        </nz-radio-group>
        @if (errors.for('decision').length) {
          <p class="error" id="decision-error">{{ errors.for('decision').join(' ') }}</p>
        }
      </fieldset>
      <div class="field">
        <label for="review-notes">Notes</label>
        <textarea nz-input id="review-notes" rows="3" formControlName="notes"
          [nzStatus]="errors.for('notes').length ? 'error' : ''"
          [attr.aria-invalid]="errors.for('notes').length > 0"
          [attr.aria-describedby]="errors.for('notes').length ? 'review-notes-error' : 'review-notes-hint'"></textarea>
        <p class="hint" id="review-notes-hint">What you checked and why (3–300 characters).</p>
        @if (errors.for('notes').length) {
          <p class="error" id="review-notes-error">{{ errors.for('notes').join(' ') }}</p>
        }
      </div>
      <button nz-button nzType="primary" nzBlock type="submit" [nzLoading]="saving()" [disabled]="saving() || !agents.hasAgent() || isCreator()">{{ saving() ? 'Saving…' : 'Record decision' }}</button>
    </form>
  `,
  styles: `
    h2 { margin: 0 0 0.5rem; font-size: 1.05rem; font-weight: 600; }
    .lead { margin: 0 0 1rem; font-size: 0.875rem; color: var(--text-2); }
    fieldset { border: 0; padding: 0; margin: 0 0 1rem; }
    legend { font-weight: 600; margin-bottom: 0.3rem; }

  `,
})
export class ReviewPanel {
  private readonly api = inject(QuotesApi);
  protected readonly agents = inject(AgentStore);

  readonly quote = input.required<Quote>();
  readonly reviewed = output<Quote>();

  readonly isCreator = computed(() => this.agents.agent().trim().toLowerCase() === this.quote().createdBy.toLowerCase());
  readonly errors = new FormErrors<Field>(['decision', 'notes']);
  readonly saving = signal(false);
  readonly form = new FormGroup({
    decision: new FormControl<'Approve' | 'Reject' | null>(null),
    notes: new FormControl('', { nonNullable: true }),
  });

  submit(): void {
    const { decision, notes } = this.form.getRawValue();
    this.saving.set(true);
    this.errors.clear();
    this.api.review(this.quote().id, decision as 'Approve' | 'Reject', notes).subscribe({
      next: (q) => {
        this.saving.set(false);
        this.reviewed.emit(q);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        this.errors.show(e);
      },
    });
  }
}
