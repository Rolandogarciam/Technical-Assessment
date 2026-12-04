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
import { MoneyPipe } from '../../../shared/money.pipe';

type Field = 'newInsuredValue' | 'effectiveDate' | 'reason';

@Component({
  selector: 'app-endorse-form',
  imports: [ReactiveFormsModule, NzInputModule, NzButtonModule, DateField, ErrorBanner, MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <h2 id="endorse-heading">Change insured value</h2>
    <p class="hint-text">Currently {{ policy().insuredValue | money }}. The premium difference is charged or returned for the days left in the term.</p>
    <app-error-banner [error]="errors.banner()" (retry)="submit()" />
    <form [formGroup]="form" (ngSubmit)="submit()" novalidate aria-labelledby="endorse-heading">
      <div class="field">
        <label for="newInsuredValue">New insured value (€)</label>
        <input nz-input id="newInsuredValue" type="number" step="0.01" inputmode="decimal" formControlName="newInsuredValue"
          [nzStatus]="errors.for('newInsuredValue').length ? 'error' : ''"
          [attr.aria-invalid]="errors.for('newInsuredValue').length > 0"
          [attr.aria-describedby]="errors.for('newInsuredValue').length ? 'newInsuredValue-error' : null" />
        @if (errors.for('newInsuredValue').length) {
          <p class="error" id="newInsuredValue-error">{{ errors.for('newInsuredValue').join(' ') }}</p>
        }
      </div>
      <div class="field">
        <label for="endorse-effectiveDate">Effective date</label>
        <app-date-field inputId="endorse-effectiveDate" formControlName="effectiveDate" [min]="policy().startDate" [max]="policy().endDate"
          [invalid]="errors.for('effectiveDate').length > 0"
          [describedBy]="errors.for('effectiveDate').length ? 'endorse-effectiveDate-error' : 'endorse-effectiveDate-hint'" />
        <p class="hint" id="endorse-effectiveDate-hint">Today or later, within {{ policy().startDate }} to {{ policy().endDate }}.</p>
        @if (errors.for('effectiveDate').length) {
          <p class="error" id="endorse-effectiveDate-error">{{ errors.for('effectiveDate').join(' ') }}</p>
        }
      </div>
      <div class="field">
        <label for="endorse-reason">Reason</label>
        <textarea nz-input id="endorse-reason" rows="2" formControlName="reason"
          [nzStatus]="errors.for('reason').length ? 'error' : ''"
          [attr.aria-invalid]="errors.for('reason').length > 0"
          [attr.aria-describedby]="errors.for('reason').length ? 'endorse-reason-error' : null"></textarea>
        @if (errors.for('reason').length) {
          <p class="error" id="endorse-reason-error">{{ errors.for('reason').join(' ') }}</p>
        }
      </div>
      <button nz-button nzType="primary" type="submit" [nzLoading]="saving()" [disabled]="saving() || !agents.hasAgent()">{{ saving() ? 'Saving…' : 'Change insured value' }}</button>
    </form>
  `,
  styles: `
    h2 { margin: 0 0 0.5rem; font-size: 1.05rem; font-weight: 600; }
    .hint-text { color: var(--text-2); font-size: 0.875rem; margin: 0 0 1rem; }
  `,
})
export class EndorseForm {
  private readonly api = inject(PoliciesApi);
  protected readonly agents = inject(AgentStore);

  readonly policy = input.required<Policy>();
  readonly endorsed = output<Policy>();

  readonly errors = new FormErrors<Field>(['newInsuredValue', 'effectiveDate', 'reason']);
  readonly saving = signal(false);
  readonly form = new FormGroup({
    newInsuredValue: new FormControl<number | null>(null),
    effectiveDate: new FormControl<string | null>(null),
    reason: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    for (const field of ['newInsuredValue', 'effectiveDate', 'reason'] as const) {
      this.form.get(field)!.valueChanges.subscribe(() => this.errors.clearField(field));
    }
  }

  submit(): void {
    this.saving.set(true);
    this.errors.clear();
    const v = this.form.getRawValue();
    this.api.endorse(this.policy().id, { newInsuredValue: v.newInsuredValue, effectiveDate: v.effectiveDate || null, reason: v.reason }).subscribe({
      next: (policy) => {
        this.saving.set(false);
        this.form.reset();
        this.endorsed.emit(policy);
      },
      error: (e: unknown) => {
        this.saving.set(false);
        this.errors.show(e);
      },
    });
  }
}
