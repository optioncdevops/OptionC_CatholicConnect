import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The date range and portal the summary and the list share (`yyyy-MM-dd`, inclusive; omitted = no limit). */
export interface AISecurityScopeQuery {
  fromDate?: string
  toDate?: string
  portal?: string
}

/** The query of the blocked request list (`AISecurity/GetAISecurityEventList`): the shared paging fields, the scope and the optional filters (omitted = no filter). */
export interface AISecurityListQuery extends PageQuery, AISecurityScopeQuery {
  category?: number
  severity?: number
  isReviewed?: boolean
}

/** The query of the summary (`AISecurity/GetAISecuritySummary`): the same date range and portal as the list. */
export type AISecuritySummaryQuery = AISecurityScopeQuery

/** A blocked request of the list. `occurredAt` and `reviewedAt` are UTC times; `tenantType` is 1 for a diocese and 2 for a parish; `severity` is 1 Low, 2 Medium, 3 High. */
export interface AISecurityRow {
  id: number
  occurredAt: string
  portal: string
  tenantType: number | null
  tenantName: string | null
  dioceseName: string | null
  parishName: string | null
  userId: number
  userName: string | null
  userEmail: string | null
  roleName: string | null
  category: number
  categoryName: string
  severity: number
  severityName: string
  messageExcerpt: string | null
  isReviewed: boolean
  reviewedByName: string | null
  reviewedAt: string | null
  reviewNote: string | null
}

/** How many blocked requests one category holds (the summary). */
export interface AISecurityCategoryCount {
  category: number
  categoryName: string
  count: number
}

/** A user with several blocked requests (the summary). */
export interface AISecurityTopUser {
  userId: number
  userName: string | null
  tenantName: string | null
  attempts: number
  lastAt: string
}

/** The figures above the list (`AISecurity/GetAISecuritySummary`). */
export interface AISecuritySummary {
  total: number
  unreviewed: number
  high: number
  medium: number
  low: number
  byCategory: AISecurityCategoryCount[]
  topUsers: AISecurityTopUser[]
}

/** The body of a review (`AISecurity/ReviewAISecurityEvent`): `isReviewed` false reopens the request. The note is optional. */
export interface AISecurityReviewInput {
  id: number
  isReviewed: boolean
  note?: string
}

/** The values of the review dialog. */
export interface AISecurityReviewFormValues {
  note: string
}
