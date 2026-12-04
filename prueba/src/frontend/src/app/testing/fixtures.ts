import { Policy } from '../core/api/policy.models';
import { Quote } from '../core/api/quote.models';

export const QUOTE: Quote = {
  id: 'q1',
  quoteNumber: 'Q-2026-000001',
  businessName: 'Café Lumière',
  businessType: 'Restaurant',
  insuredValue: 600000,
  startDate: '2026-12-10',
  endDate: '2027-12-09',
  rating: {
    ratePerThousand: 3.4,
    basePremium: 2040,
    largeValueLoadingApplied: true,
    largeValueLoading: 204,
    calculatedPremium: 2244,
    minimumApplied: false,
    annualPremium: 2244,
  },
  annualPremium: 2244,
  createdAt: '2026-12-04T10:00:00Z',
  validUntil: '2027-01-03',
  status: 'Valid',
  createdBy: 'maria.lopez',
  policyId: null,
  policyNumber: null,
  review: { required: false, ruleVersion: '2026-12', reasons: [], decision: null, reviewedBy: null, reviewedAt: null, notes: null },
};

export const PENDING_QUOTE: Quote = {
  ...QUOTE,
  id: 'q2',
  quoteNumber: 'Q-2026-000002',
  businessName: 'Taller Ruiz',
  businessType: 'Workshop',
  insuredValue: 800000,
  annualPremium: 3960,
  status: 'PendingReview',
  review: {
    required: true,
    ruleVersion: '2026-12',
    reasons: [{ code: 'HAZARDOUS_TRADE', message: 'Workshop with insured value above 750,000.00: high-hazard trades need a second check.' }],
    decision: null,
    reviewedBy: null,
    reviewedAt: null,
    notes: null,
  },
};

export const POLICY: Policy = {
  id: 'p1',
  policyNumber: 'P-2026-000001',
  quoteId: 'q1',
  quoteNumber: 'Q-2026-000001',
  businessName: 'Café Lumière',
  businessType: 'Restaurant',
  startDate: '2026-12-10',
  endDate: '2027-12-09',
  totalTermDays: 365,
  status: 'Active',
  insuredValue: 600000,
  annualPremiumInForce: 2244,
  netPremium: 2244,
  issuedAt: '2026-12-04T10:00:00Z',
  issuedBy: 'maria.lopez',
  cancellation: null,
  versions: [
    { versionNumber: 1, type: 'Issue', effectiveDate: '2026-12-10', insuredValue: 600000, annualPremium: 2244,
      recordedAt: '2026-12-04T10:00:00Z', recordedBy: 'maria.lopez', reason: 'Policy issued from quote Q-2026-000001' },
  ],
  movements: [
    { sequence: 1, type: 'Issue', effectiveDate: '2026-12-10', daysRemaining: 365, totalTermDays: 365, annualPremiumBefore: 0,
      annualPremiumAfter: 2244, amount: 2244, runningNetPremium: 2244, performedBy: 'maria.lopez', performedAt: '2026-12-04T10:00:00Z',
      reason: 'Policy issued from quote Q-2026-000001' },
  ],
};

export function problem(status: number, code: string, errors: { field: string; code: string; message: string }[] = [], detail = '') {
  return { body: { title: `${code} title`, status, code, detail, errors, traceId: 't-1' }, opts: { status, statusText: 'Error' } };
}
