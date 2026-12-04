import { HttpErrorResponse } from '@angular/common/http';

export interface ApiFieldError {
  field: string;
  code: string;
  message: string;
}

export type ApiErrorKind = 'validation' | 'business' | 'not-found' | 'unavailable';

/** Normalised form of every API failure (problem+json or network), so components never parse raw responses. */
export class ApiError extends Error {
  constructor(
    readonly kind: ApiErrorKind,
    readonly status: number,
    readonly code: string,
    readonly title: string,
    readonly detail: string,
    readonly fieldErrors: readonly ApiFieldError[] = [],
    readonly traceId?: string,
  ) {
    super(detail || title);
  }

  messagesFor(field: string): string[] {
    return this.fieldErrors.filter((e) => e.field === field).map((e) => e.message);
  }
}

interface ProblemBody {
  title?: string;
  detail?: string;
  code?: string;
  traceId?: string;
  errors?: ApiFieldError[];
}

const UNAVAILABLE_TITLE = 'The service is unavailable.';

export function toApiError(response: HttpErrorResponse): ApiError {
  const body = isProblem(response.error) ? response.error : undefined;

  if (response.status === 0 || response.status >= 500 || !body) {
    return new ApiError(
      'unavailable',
      response.status,
      body?.code ?? 'SERVICE_UNAVAILABLE',
      UNAVAILABLE_TITLE,
      'The request could not be completed. Please try again in a moment.',
      [],
      body?.traceId,
    );
  }

  const kind: ApiErrorKind =
    response.status === 400 ? 'validation' : response.status === 404 ? 'not-found' : 'business';

  return new ApiError(
    kind,
    response.status,
    body.code ?? 'ERROR',
    body.title ?? 'The request failed.',
    body.detail ?? '',
    body.errors ?? [],
    body.traceId,
  );
}

function isProblem(value: unknown): value is ProblemBody {
  return typeof value === 'object' && value !== null && 'code' in value;
}
