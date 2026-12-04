import { HttpErrorResponse } from '@angular/common/http';
import { toApiError } from './api-error';

const problem = (status: number, body: object) => new HttpErrorResponse({ status, error: body });

describe('toApiError', () => {
  it('maps a 400 problem with field errors to a validation error', () => {
    const error = toApiError(
      problem(400, {
        title: 'The request has invalid fields.',
        detail: '1 field is invalid.',
        code: 'VALIDATION_FAILED',
        traceId: 't-1',
        errors: [{ field: 'startDate', code: 'START_DATE_OUT_OF_WINDOW', message: 'Start date must be between A and B.' }],
      }),
    );

    expect(error.kind).toBe('validation');
    expect(error.code).toBe('VALIDATION_FAILED');
    expect(error.messagesFor('startDate')).toEqual(['Start date must be between A and B.']);
    expect(error.messagesFor('insuredValue')).toEqual([]);
  });

  it('maps a 404 problem to not-found and keeps title and detail', () => {
    const error = toApiError(problem(404, { title: 'Resource not found.', detail: 'No quote has id x.', code: 'QUOTE_NOT_FOUND', errors: [] }));

    expect(error.kind).toBe('not-found');
    expect(error.code).toBe('QUOTE_NOT_FOUND');
    expect(error.detail).toBe('No quote has id x.');
  });

  it('maps 422 and 409 to business errors', () => {
    expect(toApiError(problem(422, { code: 'QUOTE_EXPIRED', title: 'Expired' })).kind).toBe('business');
    expect(toApiError(problem(409, { code: 'QUOTE_ALREADY_ISSUED', title: 'Issued' })).kind).toBe('business');
  });

  it('treats a network failure (status 0) as unavailable', () => {
    const error = toApiError(new HttpErrorResponse({ status: 0, error: new ProgressEvent('error') }));

    expect(error.kind).toBe('unavailable');
    expect(error.title).toBe('The service is unavailable.');
  });

  it('treats a 500 as unavailable and keeps the traceId', () => {
    const error = toApiError(problem(500, { code: 'INTERNAL_ERROR', title: 'x', detail: 'y', traceId: 'abc' }));

    expect(error.kind).toBe('unavailable');
    expect(error.traceId).toBe('abc');
  });

  it('treats a non-problem body (e.g. proxy HTML page) as unavailable', () => {
    expect(toApiError(new HttpErrorResponse({ status: 502, error: '<html>Bad gateway</html>' })).kind).toBe('unavailable');
  });
});
