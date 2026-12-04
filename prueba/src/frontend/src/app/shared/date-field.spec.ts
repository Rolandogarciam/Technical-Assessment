import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { DateField, formatIsoDate, parseIsoDate } from './date-field';

@Component({
  imports: [DateField, ReactiveFormsModule],
  template: `<app-date-field inputId="d" [formControl]="control" [invalid]="true" describedBy="d-error" />`,
})
class Host {
  readonly control = new FormControl<string | null>('2026-12-10');
}

@Component({
  imports: [DateField, ReactiveFormsModule],
  template: `<app-date-field inputId="w" [formControl]="control" min="2026-12-04" max="2027-02-02" />`,
})
class WindowHost {
  readonly control = new FormControl<string | null>(null);
}

describe('DateField', () => {
  it('converts between the API date string and a local Date without shifting the day', () => {
    const date = parseIsoDate('2027-02-28')!;
    expect([date.getFullYear(), date.getMonth(), date.getDate()]).toEqual([2027, 1, 28]);
    expect(formatIsoDate(new Date(2026, 11, 4, 23, 59))).toBe('2026-12-04');
    expect(parseIsoDate('')).toBeNull();
    expect(formatIsoDate(null)).toBeNull();
  });

  it('renders an NG-ZORRO picker showing the form value, with the field id and ARIA state on its input', async () => {
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    await fixture.whenStable();
    fixture.detectChanges();

    const input = (fixture.nativeElement as HTMLElement).querySelector<HTMLInputElement>('nz-date-picker input#d')!;
    expect(input).not.toBeNull();
    expect(input.value).toBe('2026-12-10');
    expect(input.getAttribute('aria-invalid')).toBe('true');
    expect(input.getAttribute('aria-describedby')).toBe('d-error');
    expect(input.readOnly).toBe(true);
  });

  it('writes the picked date back to the form as yyyy-MM-dd', () => {
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const field = fixture.debugElement.children[0].componentInstance as DateField;
    (field as unknown as { changed(d: Date | null): void }).changed(new Date(2027, 0, 5));
    expect(fixture.componentInstance.control.value).toBe('2027-01-05');
  });

  it('disables days outside min and max, keeping both ends selectable', () => {
    const fixture = TestBed.createComponent(WindowHost);
    fixture.detectChanges();
    const field = fixture.debugElement.query((d) => d.name === 'app-date-field').componentInstance as unknown as {
      disabledDate: () => ((d: Date) => boolean) | undefined;
    };
    const isDisabled = field.disabledDate()!;
    expect(isDisabled(new Date(2026, 11, 3))).toBe(true);
    expect(isDisabled(new Date(2026, 11, 4, 18, 30))).toBe(false);
    expect(isDisabled(new Date(2027, 1, 2, 23, 59))).toBe(false);
    expect(isDisabled(new Date(2027, 1, 3))).toBe(true);
  });

  it('leaves every day enabled when no window is given', () => {
    const fixture = TestBed.createComponent(Host);
    fixture.detectChanges();
    const field = fixture.debugElement.query((d) => d.name === 'app-date-field').componentInstance as unknown as {
      disabledDate: () => unknown;
    };
    expect(field.disabledDate()).toBeUndefined();
  });
});
