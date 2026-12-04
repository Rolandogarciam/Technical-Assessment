import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { NzIconModule } from 'ng-zorro-antd/icon';

type Tone = 'ok' | 'warn' | 'danger' | 'info' | 'neutral';

const STYLES: Record<string, { tone: Tone; icon: string; label?: string }> = {
  Valid: { tone: 'ok', icon: 'check-circle' },
  Active: { tone: 'ok', icon: 'check-circle' },
  Approved: { tone: 'ok', icon: 'check-circle' },
  PendingReview: { tone: 'warn', icon: 'warning', label: 'Pending review' },
  Issued: { tone: 'info', icon: 'file-done' },
  Rejected: { tone: 'danger', icon: 'close-circle' },
  Cancelled: { tone: 'danger', icon: 'stop' },
  Expired: { tone: 'neutral', icon: 'clock-circle' },
};

/** Status as an icon plus coloured text (the prototype's StatusText), never colour alone. */
@Component({
  selector: 'app-status-badge',
  imports: [NzIconModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `<span class="status" [class]="'status ' + style().tone"><nz-icon [nzType]="style().icon" aria-hidden="true" />{{ label() }}</span>`,
  styles: `
    .status { display: inline-flex; align-items: center; gap: 0.375rem; font-size: 0.75rem; font-weight: 500; white-space: nowrap; }
    .ok { color: #047857; }
    .warn { color: #b45309; }
    .danger { color: #b91c1c; }
    .info { color: #1d4ed8; }
    .neutral { color: #475569; }
  `,
})
export class StatusBadge {
  readonly status = input.required<string>();
  readonly style = computed(() => STYLES[this.status()] ?? { tone: 'neutral' as Tone, icon: 'clock-circle' });
  readonly label = computed(() => this.style().label ?? this.status());
}
