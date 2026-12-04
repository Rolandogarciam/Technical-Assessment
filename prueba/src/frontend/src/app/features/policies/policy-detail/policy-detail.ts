import { DatePipe, LowerCasePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { NzTableModule } from 'ng-zorro-antd/table';
import { ApiError } from '../../../core/api/api-error';
import { PoliciesApi } from '../../../core/api/policies-api';
import { Policy } from '../../../core/api/policy.models';
import { BUSINESS_TYPE_LABELS } from '../../../core/api/quote.models';
import { ErrorBanner } from '../../../shared/error-banner';
import { MoneyPipe } from '../../../shared/money.pipe';
import { StatusBadge } from '../../../shared/status-badge';
import { EndorseForm } from '../endorse-form/endorse-form';
import { CancelForm } from '../cancel-form/cancel-form';
import { AgentStore } from '../../../core/agent/agent-store';

@Component({
  selector: 'app-policy-detail',
  imports: [RouterLink, MoneyPipe, StatusBadge, ErrorBanner, DatePipe, LowerCasePipe, EndorseForm, CancelForm, NzTableModule, NzIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './policy-detail.html',
  styleUrl: './policy-detail.css',
})
export class PolicyDetail implements OnInit {
  private readonly api = inject(PoliciesApi);
  protected readonly agents = inject(AgentStore);

  readonly id = input.required<string>();
  readonly policy = signal<Policy | null>(null);
  readonly error = signal<ApiError | null>(null);
  readonly typeLabel = computed(() => {
    const p = this.policy();
    return p ? BUSINESS_TYPE_LABELS[p.businessType] : '';
  });

  onChanged(policy: Policy): void {
    this.policy.set(policy);
  }

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.error.set(null);
    this.api.get(this.id()).subscribe({
      next: (p) => this.policy.set(p),
      error: (e: ApiError) => this.error.set(e),
    });
  }
}
