import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** The date range of a usage query (`yyyy-MM-dd`, inclusive); both ends are optional on the detail list and required on the summary. */
export interface AIUsageRange {
  dateFrom?: string
  dateTo?: string
}

/** The query of the usage detail (`AIUsage/GetAIUsageList`): the paging fields, the range and the account, model and outcome filters (omitted = no filter). */
export interface AIUsageListQuery extends PageQuery, AIUsageRange {
  accountId?: number
  modelId?: number
  status?: number
}

/** The query of the usage summary (`AIUsage/GetAIUsageSummary`): both dates are required by the API. */
export interface AIUsageSummaryQuery extends PageQuery {
  dateFrom: string
  dateTo: string
}

/** A row of the usage detail. `createdAt` is a UTC time without `Z`. `source` is 1 for a model call and 2 for an answer from the FAQ (no tokens, `savedTokens` is the estimate of what it saved). */
export interface AIUsageRow {
  id: number
  accountId: number
  accountName: string | null
  tenantType: number | null
  userId: number
  userName: string | null
  keySource: number | null
  isBillable: boolean
  providerName: string | null
  modelCode: string | null
  inputTokens: number
  outputTokens: number
  cacheReadTokens: number
  cacheWriteTokens: number
  weightedTokens: number
  outcome: number
  errorCode: string | null
  isEstimated: boolean
  createdAt: string
  source: number
  savedTokens: number
}

/** The figures a summary row and the totals share. `cacheHitRatio` is between 0 and 1 (cache read tokens over input, cache read and cache write tokens) and null when no input was sent. */
export interface AIUsageTotals {
  requests: number
  weightedTokens: number
  inputTokens: number
  outputTokens: number
  faqAnswerCount: number
  savedTokens: number
  cacheReadTokens: number
  cacheWriteTokens: number
  cacheHitRatio: number | null
}

/** A row of the usage summary: one account. */
export interface AIUsageSummaryRow extends AIUsageTotals {
  accountId: number
  accountName: string | null
  tenantType: number | null
}

/** One page of the summary with the totals of the whole range (not only of the page). */
export interface AIUsageSummaryPage extends PagedResult<AIUsageSummaryRow> {
  totals: AIUsageTotals
}

/** A customer of the account filter (`AICustomer/GetAICustomerList`): only the id and the name are read. */
export interface AIAccountOption {
  id: number
  tenantName: string
}

/** A model of the model filter (`AIProvider/GetAIModelList`): only the id and the names are read. */
export interface AIModelOption {
  id: number
  providerName: string
  modelCode: string
  displayName: string
}

/** The query of the account select: one page of customers that match the typed text. */
export type AIAccountChoiceQuery = PageQuery
