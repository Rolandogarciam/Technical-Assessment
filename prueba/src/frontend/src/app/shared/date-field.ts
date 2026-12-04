import { ChangeDetectionStrategy, Component, ElementRef, afterRenderEffect, computed, forwardRef, inject, input, signal } from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { NzDatePickerModule } from 'ng-zorro-antd/date-picker';

/** 'yyyy-MM-dd' → local Date (no time-zone shift), or null. */
export function parseIsoDate(value: string | null | undefined): Date | null {
  const m = /^(\d{4})-(\d{2})-(\d{2})$/.exec(value ?? '');
  return m ? new Date(Number(m[1]), Number(m[2]) - 1, Number(m[3])) : null;
}

/** Local Date → 'yyyy-MM-dd' (never toISOString, which would shift the day in UTC). */
export function formatIsoDate(date: Date | null | undefined): string | null {
  if (!date) return null;
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

/**
 * NG-ZORRO date picker whose form value is the API's 'yyyy-MM-dd' string, so forms and requests keep
 * plain ISO dates. Dates are picked from the calendar only (the text box is read-only), so days outside
 * min/max cannot be entered; the API still validates every date.
 */
@Component({
  selector: 'app-date-field',
  imports: [FormsModule, NzDatePickerModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => DateField), multi: true }],
  template: `
    <nz-date-picker [nzId]="inputId()" nzFormat="yyyy-MM-dd" nzPlaceHolder="Select a date" nzInputReadOnly [nzStatus]="invalid() ? 'error' : ''"
      [nzDisabledDate]="disabledDate()" [nzDisabled]="disabled()" [ngModel]="date()" (ngModelChange)="changed($event)"
      (nzOnOpenChange)="!$event && onTouched()" />
  `,
  styles: `
    :host { display: block; }
    nz-date-picker { width: 100%; }
  `,
})
export class DateField implements ControlValueAccessor {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);

  readonly inputId = input.required<string>();
  readonly invalid = input(false);
  readonly describedBy = input<string | null>(null);
  readonly min = input<string | null>(null);
  readonly max = input<string | null>(null);

  protected readonly date = signal<Date | null>(null);
  protected readonly disabled = signal(false);
  protected readonly disabledDate = computed(() => {
    const min = parseIsoDate(this.min());
    const max = parseIsoDate(this.max());
    if (!min && !max) return undefined;
    return (d: Date) => {
      const day = new Date(d.getFullYear(), d.getMonth(), d.getDate());
      return (!!min && day < min) || (!!max && day > max);
    };
  });

  private onChange: (value: string | null) => void = () => {};
  protected onTouched: () => void = () => {};

  constructor() {
    // The picker renders its own <input>; put the field's ARIA state on it so labels and errors are announced.
    afterRenderEffect(() => {
      const el = this.host.nativeElement.querySelector('input');
      if (!el) return;
      el.setAttribute('aria-invalid', String(this.invalid()));
      const describedBy = this.describedBy();
      if (describedBy) el.setAttribute('aria-describedby', describedBy);
      else el.removeAttribute('aria-describedby');
    });
  }

  protected changed(date: Date | null): void {
    this.date.set(date);
    this.onChange(formatIsoDate(date));
  }

  writeValue(value: string | null): void {
    this.date.set(parseIsoDate(value));
  }

  registerOnChange(fn: (value: string | null) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.disabled.set(disabled);
  }
}
