import { BusinessTypeCode } from './quote.models';

export type PolicyStatus = 'Active' | 'Cancelled' | 'Expired';
export type PolicyEventType = 'Issue' | 'Endorsement' | 'Cancellation';

export interface PolicyVersion {
  versionNumber: number;
  type: PolicyEventType;
  effectiveDate: string;
  insuredValue: number;
  annualPremium: number;
  recordedAt: string;
  recordedBy: string;
  reason: string;
}

export interface PremiumMovement {
  sequence: number;
  type: PolicyEventType;
  effectiveDate: string;
  daysRemaining: number;
  totalTermDays: number;
  annualPremiumBefore: number;
  annualPremiumAfter: number;
  amount: number;
  runningNetPremium: number;
  performedBy: string;
  performedAt: string;
  reason: string;
}

export interface PolicyCancellation {
  effectiveDate: string;
  refund: number;
  cancelledAt: string;
  cancelledBy: string;
  reason: string;
}

export interface Policy {
  id: string;
  policyNumber: string;
  quoteId: string;
  quoteNumber: string;
  businessName: string;
  businessType: BusinessTypeCode;
  startDate: string;
  endDate: string;
  totalTermDays: number;
  status: PolicyStatus;
  insuredValue: number;
  annualPremiumInForce: number;
  netPremium: number;
  issuedAt: string;
  issuedBy: string;
  cancellation: PolicyCancellation | null;
  versions: PolicyVersion[];
  movements: PremiumMovement[];
}

export interface PolicySummary {
  id: string;
  policyNumber: string;
  businessName: string;
  businessType: BusinessTypeCode;
  startDate: string;
  endDate: string;
  status: PolicyStatus;
  insuredValue: number;
  annualPremiumInForce: number;
  issuedAt: string;
}

export interface PolicySearchQuery {
  search?: string;
  status?: PolicyStatus | '';
  page?: number;
  pageSize?: number;
}
