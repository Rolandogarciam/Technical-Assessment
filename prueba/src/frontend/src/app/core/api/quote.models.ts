export type BusinessTypeCode = 'Office' | 'RetailShop' | 'Restaurant' | 'Workshop';
export type QuoteStatus = 'Valid' | 'PendingReview' | 'Approved' | 'Rejected' | 'Expired' | 'Issued';
export type ReviewDecision = 'Approved' | 'Rejected';

export interface BusinessType {
  code: BusinessTypeCode;
  label: string;
  ratePerThousand: number;
}

export interface CreateQuoteRequest {
  businessName: string | null;
  businessType: BusinessTypeCode | null;
  insuredValue: number | null;
  startDate: string | null;
}

export interface QuoteRating {
  ratePerThousand: number;
  basePremium: number;
  largeValueLoadingApplied: boolean;
  largeValueLoading: number;
  calculatedPremium: number;
  minimumApplied: boolean;
  annualPremium: number;
}

export interface Quote {
  id: string;
  quoteNumber: string;
  businessName: string;
  businessType: BusinessTypeCode;
  insuredValue: number;
  startDate: string;
  endDate: string;
  rating: QuoteRating;
  annualPremium: number;
  createdAt: string;
  validUntil: string;
  status: QuoteStatus;
  createdBy: string;
  policyId: string | null;
  policyNumber: string | null;
  review: QuoteReview;
}

export interface QuoteReview {
  required: boolean;
  ruleVersion: string | null;
  reasons: { code: string; message: string }[];
  decision: ReviewDecision | null;
  reviewedBy: string | null;
  reviewedAt: string | null;
  notes: string | null;
}

/** Start dates a new quote accepts (yyyy-MM-dd), from the server's business date. */
export interface StartDateWindow {
  today: string;
  earliest: string;
  latest: string;
}

export interface ReviewRules {
  enabled: boolean;
  version: string;
  largeSumInsuredThreshold: number;
  hazardousTrades: BusinessTypeCode[];
  hazardousTradeThreshold: number;
  conditions: { code: string; description: string }[];
}

export interface QuoteListQuery {
  status?: QuoteStatus | '';
  search?: string;
  page?: number;
  pageSize?: number;
}

export const BUSINESS_TYPE_LABELS: Record<BusinessTypeCode, string> = {
  Office: 'Office',
  RetailShop: 'Retail shop',
  Restaurant: 'Restaurant',
  Workshop: 'Workshop',
};
