import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/**
 * The query of the customer report (`AICustomerReport/GetAICustomerReport`): the paging fields, the date range (both dates are required by the API) and the optional filters (omitted = no filter).
 * `tenantType` is 1 for a diocese and 2 for a parish; `usage` is 1 for customers with usage in the range and 2 for customers with none.
 */
export interface AICustomerReportQuery extends PageQuery {
  dateFrom: string
  dateTo: string
  tenantType?: number
  isEnabled?: boolean
  usage?: number
}

/**
 * A customer of the report. `tenantType` is 1 for a diocese and 2 for a parish; `limitPeriod` is 1 for a total limit and 2 for a monthly one. The token limit, the tokens used and the tokens
 * remaining are null when the customer has no token limit; `lastUsedAt` is a UTC time and null when the customer never used the assistant.
 */
export interface AICustomerReportRow {
  accountId: number
  tenantType: number
  customerName: string
  dioceseName: string | null
  isEnabled: boolean
  allowAllUsers: boolean
  allowedUserCount: number
  activeUserCount: number
  requests: number
  weightedTokens: number
  inputTokens: number
  outputTokens: number
  faqAnswerCount: number
  savedTokens: number
  thumbsUp: number
  thumbsDown: number
  hasKey: boolean
  tokenLimit: number | null
  limitPeriod: number | null
  tokensUsed: number | null
  tokensRemaining: number | null
  lastUsedAt: string | null
}

/** The figures of the whole report (every customer that matches the filters, not only the page). */
export interface AICustomerReportTotals {
  customerCount: number
  enabledCount: number
  disabledCount: number
  withUsageCount: number
  requests: number
  weightedTokens: number
  inputTokens: number
  outputTokens: number
  faqAnswerCount: number
  savedTokens: number
}

/** One page of the report with the totals of the whole report. */
export interface AICustomerReportPage extends PagedResult<AICustomerReportRow> {
  totals: AICustomerReportTotals
}
