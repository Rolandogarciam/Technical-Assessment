import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { NzAlertModule } from 'ng-zorro-antd/alert';
import { NzButtonModule } from 'ng-zorro-antd/button';
import { NzIconModule } from 'ng-zorro-antd/icon';
import { ApiError } from '../core/api/api-error';

@Component({
  selector: 'app-error-banner',
  imports: [NzAlertModule, NzButtonModule, NzIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (error(); as e) {
      <div class="banner" role="alert">
        <nz-alert nzType="error" nzShowIcon [nzMessage]="e.title" [nzDescription]="body" />
        <ng-template #body>
          @if (e.detail) {
            <p class="detail">{{ e.detail }}</p>
          }
          @if (e.kind === 'unavailable') {
            @if (e.traceId) {
              <p class="trace">Reference: {{ e.traceId }}</p>
            }
            <button nz-button nzSize="small" type="button" (click)="retry.emit()"><nz-icon nzType="reload" />Try again</button>
          } @else {
            <p class="trace">{{ e.code }} · HTTP {{ e.status }}@if (e.traceId) { · {{ e.traceId }} }</p>
          }
        </ng-template>
      </div>
    }
  `,
  styles: `
    .banner { margin-bottom: 1rem; }
    .detail { margin: 0; }
    .trace { margin: 0.35rem 0 0.5rem; font-family: var(--font-mono); font-size: 0.6875rem; color: rgb(185 28 28 / 0.8); }
  `,
})
export class ErrorBanner {
  readonly error = input<ApiError | null>(null);
  readonly retry = output<void>();
}
