import { ChangeDetectionStrategy, Component, inject, input, output, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzInputModule } from 'ng-zorro-antd/input';
import { AgentStore } from '../../../core/agent/agent-store';
import { PoliciesApi } from '../../../core/api/policies-api';
import { Policy } from '../../../core/api/policy.models';
import { ErrorBanner } from '../../../shared/error-banner';
import { FormErrors } from '../../../shared/form-errors';
import { DateField } from '../../../shared/date-field';

type Field = 'effectiveDate' | 'reason';

@Component({
  selector: 'app-cancel-form',
  imports: [ReactiveFormsModule, NzInputModule, NzButtonModule, DateField, ErrorBanner],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 id="cancel-heading">Cancel policy</h2>
    <p class="hint-text">The premium in force is refunded for the days left in the term. A cancelled policy cannot be changed again.</p>
    <app-error-banner [error]="errors.banner()" (retry)="send()" />
    <form [formGroup]="form" (ngSubmit)="confirming() ? send() : confirming.set(true)" novalidate aria-labelledby="cancel-heading">
      <div class="field">
        <label for="cancel-effectiveDate">Effective date</label>
        <app-date-field inputId="cancel-effectiveDate" formControlName="effectiveDate" [min]="policy().startDate" [max]="policy().endDate"
          [invalid]="errors.for('effectiveDate').length > 0"
          [describedBy]="errors.for('effectiveDate').length ? 'cancel-effectiveDate-error' : null" />
        @if (errors.for('effectiveDate').length) {
          <p class="error" id="cancel-effectiveDate-error">{{ errors.for('effectiveDate').join(' ') }}</p>
        }
      </div>
      <div class="field">
        <label for="cancel-reason">Reason</label>
        <textarea nz-input id="cancel-reason" rows="2" formControlName="reason"
          [nzStatus]="errors.for('reason').length ? 'error' : ''"
          [attr.aria-invalid]="errors.for('reason').length > 0"
          [attr.aria-describedby]="errors.for('reason').length ? 'cancel-reason-error' : null"></textarea>
        @if (errors.for('reason').length) {
          <p class="error" id="cancel-reason-error">{{ errors.for('reason').join(' ') }}</p>
        }
      </div>
      @if (confirming()) {
        <p class="notice warn" role="status">Cancel policy {{ policy().policyNumber }}? This cannot be undone.</p>
        <div class="row">
          <button nz-button nzType="primary" nzDanger type="submit" [nzLoading]="saving()" [disabled]="saving() || !agents.hasAgent()">{{ saving() ? 'Cancelling…' : 'Confirm cancellation' }}</button>
          <button nz-button type="button" (click)="confirming.set(false)">Keep policy</button>
        </div>
      } @else {
        <button nz-button nzDanger type="submit" [disabled]="!agents.hasAgent()">Cancel policy…</button>
      }
    </form>
  `,
  styles: `
    h2 { margin: 0 0 0.5rem; font-size: 1.05rem; font-weight: 600; }
    .hint-text { color: var(--text-2); font-size: 0.875rem; margin: 0 0 1rem; }
    .row { display: flex; gap: 0.75rem; flex-wrap: wrap; }
  `,
})
export class CancelForm {
  private readonly api = inject(PoliciesApi);
  protected readonly agents = inject(AgentStore);

  readonly policy = input.required<Policy>();
  readonly cancelled = output<Policy>();

  readonly errors = new FormErrors<Field>(['effectiveDate', 'reason']);
  readonly confirming = signal(false);
  readonly saving = signal(false);
  readonly form = new FormGroup({
    effectiveDate: new FormControl<string | null>(null),
    reason: new FormControl('', { nonNullable: true }),
  });

  send(): void {
    this.saving.set(true);
    this.errors.clear();
    const v = this.form.getRawValue();
    this.api.cancel(this.policy().id, { effectiveDate: v.effectiveDate || null, reason: v.reason }).subscribe({
      next: (policy) => {
        this.saving.set(false);
        this.confirming.set(false);
        this.cancelled.emit(policy);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        this.confirming.set(false);
        this.errors.show(e);
      },
    });
  }
}
