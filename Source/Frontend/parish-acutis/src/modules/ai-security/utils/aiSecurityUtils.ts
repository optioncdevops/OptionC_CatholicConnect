import type { DateRange, Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { formatUtcDateTime, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, flagToBoolean, joinFilled, shortenText, toPositiveInt } from '@app/utilities/valueConvert'
import type { AISecurityCategoryCount, AISecurityListQuery, AISecurityReviewFormValues, AISecurityReviewInput, AISecurityRow, AISecuritySummaryQuery } from '../types/AISecurity.types'

/** The route of the AI Security screen (menu "AI Security", feature 29: one page). */
export const AI_SECURITY_PATHS = Object.freeze({ list: '/ai-security' } as const)

/** How many days back the list starts (today included). */
const DEFAULT_RANGE_DAYS = 30

/** The longest request text a grid cell shows before the full text is left to the details dialog. */
const REQUEST_PREVIEW_LENGTH = 90

/** The severities of a blocked request; the values are what the API stores, as text because a select keeps text. */
export const AI_SECURITY_SEVERITY_OPTIONS: readonly Option[] = Object.freeze([
  { value: '3', label: 'High' },
  { value: '2', label: 'Medium' },
  { value: '1', label: 'Low' },
])

/** The portals that record blocked requests; the values are the portal codes of the API. */
export const AI_SECURITY_PORTAL_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'diocese', label: 'Diocese' },
  { value: 'parish', label: 'Parish' },
])

/** The review states of the status filter: New is a request nobody has reviewed yet. The values are text because a select keeps text. */
export const AI_SECURITY_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '0', label: 'New' },
  { value: '1', label: 'Reviewed' },
])

/** The badge colour of a severity (3 High, 2 Medium, 1 Low). */
export const AI_SECURITY_SEVERITY_TONES: Readonly<Record<number, BadgeTone>> = Object.freeze({ 3: 'danger', 2: 'warning', 1: 'neutral' })

/** The text of the kind of a customer for a grid cell (1 diocese, 2 parish). */
export const aiSecurityTenantLabel = (value: number | null): string => (value === 1 ? 'Diocese' : value === 2 ? 'Parish' : '-')

/** The organization of a blocked request: its name, or `-` when the API sent none. */
export const aiSecurityOrganization = (row: AISecurityRow): string => joinFilled([row.tenantName])

/** The diocese and parish of a request for the details dialog (a diocese user has no parish). */
export const aiSecurityLocation = (row: AISecurityRow): string => joinFilled([row.dioceseName, row.parishName], ' / ')

/** The user of a request for a grid cell: the name, then the e-mail address in brackets when there is one. */
export const aiSecurityUser = (row: AISecurityRow): string => {
  const name = emptyToUndefined(row.userName)
  const email = emptyToUndefined(row.userEmail)
  return name !== undefined && email !== undefined ? `${name} (${email})` : (name ?? email ?? '-')
}

/** The request text cut for a grid cell; the full text is in the details dialog. */
export const aiSecurityRequestPreview = (row: AISecurityRow): string => shortenText(row.messageExcerpt, REQUEST_PREVIEW_LENGTH) || '-'

/** The reviewer and the review time of a reviewed request for a grid cell, in the user's time zone (`-` for a part the API did not send). */
export const aiSecurityReviewedBy = (row: AISecurityRow): string => joinFilled([row.reviewedByName, row.reviewedAt ? formatUtcDateTime(row.reviewedAt) : null])

/** The filters of the screen; a cleared select is `null`. */
export interface AISecurityFilters {
  range: DateRange
  severity: string | null
  portal: string | null
  status: string | null
  category: string | null
}

/** The filters before the person picks any: the last 30 days, every severity, portal, status and category. */
export const defaultSecurityFilters = (): AISecurityFilters => {
  const today = todayIsoDate()
  return { range: { from: shiftIsoDate(today, 0, 1 - DEFAULT_RANGE_DAYS), to: today }, severity: null, portal: null, status: null, category: null }
}

/** The date range and portal of the filters as the query of the summary (an empty date is left out). */
export const toSecurityScopeQuery = (filters: AISecurityFilters): AISecuritySummaryQuery => ({
  fromDate: emptyToUndefined(filters.range.from),
  toDate: emptyToUndefined(filters.range.to),
  portal: filters.portal ?? undefined,
})

/** The filters of the list as the query fields (a cleared filter is left out). */
export const toSecurityFilterQuery = (filters: AISecurityFilters): Pick<AISecurityListQuery, 'fromDate' | 'toDate' | 'portal' | 'category' | 'severity' | 'isReviewed'> => ({
  ...toSecurityScopeQuery(filters),
  category: toPositiveInt(filters.category),
  severity: toPositiveInt(filters.severity),
  isReviewed: filters.status === null ? undefined : flagToBoolean(filters.status),
})

/** The categories the summary counted as select options (the names come from the API). */
export const categoryOptions = (categories: readonly AISecurityCategoryCount[]): Option[] => categories.map((item) => ({ value: String(item.category), label: item.categoryName }))

/** The review form values of a request: the note it already has. */
export const toReviewFormValues = (row: AISecurityRow): AISecurityReviewFormValues => ({ note: row.reviewNote ?? '' })

/** The body of a review of `row`: a reviewed request is reopened, a new one is marked reviewed. A blank note is left out. */
export const toReviewInput = (row: AISecurityRow, values: AISecurityReviewFormValues): AISecurityReviewInput => ({
  id: row.id,
  isReviewed: !row.isReviewed,
  note: emptyToUndefined(values.note),
})
