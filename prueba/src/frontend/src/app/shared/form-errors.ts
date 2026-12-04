import { signal } from '@angular/core';
import { ApiError } from '../core/api/api-error';

/** Splits an API error into inline messages for known fields and a banner error for everything else. */
export class FormErrors<F extends string> {
  readonly byField = signal<Partial<Record<F, string[]>>>({});
  readonly banner = signal<ApiError | null>(null);

  constructor(private readonly fields: readonly F[]) {}

  for(field: F): string[] {
    return this.byField()[field] ?? [];
  }

  clear(): void {
    this.byField.set({});
    this.banner.set(null);
  }

  clearField(field: F): void {
    if (this.byField()[field]) this.byField.update(({ [field]: _, ...rest }) => rest as Partial<Record<F, string[]>>);
  }

  show(error: unknown): void {
    if (!(error instanceof ApiError)) {
      this.banner.set(new ApiError('unavailable', 0, 'CLIENT_ERROR', 'Something went wrong.', 'Please try again.'));
      return;
    }
    const byField: Partial<Record<F, string[]>> = {};
    for (const field of this.fields) {
      const messages = error.messagesFor(field);
      if (messages.length) byField[field] = messages;
    }
    this.byField.set(byField);
    const unmapped = error.fieldErrors.filter((e) => !this.fields.includes(e.field as F));
    this.banner.set(error.fieldErrors.length > 0 && unmapped.length === 0 ? null : error);
  }
}
