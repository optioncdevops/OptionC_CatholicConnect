import type { DateRange, Option } from '@app/components/formControls'
import { formatUtcDateTime, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { formatInteger } from '@app/utilities/numberFormat'
import { flagToBoolean, toPositiveInt } from '@app/utilities/valueConvert'
import type { AICustomerReportQuery, AICustomerReportRow } from '../types/AICustomerReport.types'

/** The route of the AI Customer Report screen (menu "AI Customer Report": one page). */
export const AI_CUSTOMER_REPORT_PATHS = Object.freeze({ list: '/ai-customer-report' } as const)

/** How many days back the report starts (today included). */
const DEFAULT_RANGE_DAYS = 30

/** The kinds of customer; the values are what the API stores, as text because a select keeps text. */
export const AI_CUSTOMER_REPORT_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Parish' },
])

/** The AI states of the status filter; the values are text because a select keeps text (`'1'` enabled, `'0'` disabled). */
export const AI_CUSTOMER_REPORT_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Enabled' },
  { value: '0', label: 'Disabled' },
])

/** The usage filter: customers with usage in the range or with none; the values are what the API reads. */
export const AI_CUSTOMER_REPORT_USAGE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'With Usage' },
  { value: '2', label: 'No Usage' },
])

/** The text of the kind of a customer for a grid cell (1 diocese, 2 parish). */
export const aiCustomerReportTypeLabel = (value: number): string => (value === 1 ? 'Diocese' : value === 2 ? 'Parish' : '-')

/** The diocese of a parish for a grid cell; a diocese has none. */
export const aiCustomerReportDiocese = (row: AICustomerReportRow): string => (row.tenantType === 2 ? (row.dioceseName ?? '-') : '-')

/** The text of the AI state of a customer. */
export const aiCustomerReportStatusLabel = (row: AICustomerReportRow): string => (row.isEnabled ? 'Enabled' : 'Disabled')

/** Who may use the assistant: every user, or the number of users picked (with the right singular or plural). */
export const aiCustomerReportAccessLabel = (row: AICustomerReportRow): string =>
  row.allowAllUsers ? 'All Users' : `${formatInteger(row.allowedUserCount)} Selected ${row.allowedUserCount === 1 ? 'User' : 'Users'}`

/** The token limit of a customer: `No Limit`, or the limit with its period (1 total, 2 monthly). */
export const aiCustomerReportLimitLabel = (row: AICustomerReportRow): string => {
  if (row.tokenLimit === null) return 'No Limit'
  const period = row.limitPeriod === 1 ? ' Total' : row.limitPeriod === 2 ? ' Monthly' : ''
  return `${formatInteger(row.tokenLimit)}${period}`
}

/** When the customer last used the assistant, or `Never`. */
export const aiCustomerReportLastUsedLabel = (value: string | null): string => (value === null ? 'Never' : formatUtcDateTime(value))

/** The filters of the screen; a cleared select is `null`. */
export interface AICustomerReportFilters {
  range: DateRange
  tenantType: string | null
  status: string | null
  usage: string | null
}

/** The filters before the person picks any: the last 30 days, every type, status and usage. */
export const defaultCustomerReportFilters = (): AICustomerReportFilters => {
  const today = todayIsoDate()
  return { range: { from: shiftIsoDate(today, 0, 1 - DEFAULT_RANGE_DAYS), to: today }, tenantType: null, status: null, usage: null }
}

/** The filters as the query fields (a cleared filter is left out). */
export const toCustomerReportFilterQuery = (filters: AICustomerReportFilters): Pick<AICustomerReportQuery, 'dateFrom' | 'dateTo' | 'tenantType' | 'isEnabled' | 'usage'> => ({
  dateFrom: filters.range.from,
  dateTo: filters.range.to,
  tenantType: toPositiveInt(filters.tenantType),
  isEnabled: filters.status === null ? undefined : flagToBoolean(filters.status),
  usage: toPositiveInt(filters.usage),
})
