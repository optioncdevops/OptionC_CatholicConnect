import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { ComplianceItemKind, ComplianceItemStatus, ComplianceRenewalQuery } from '../types/ComplianceRenewal.types'

/** The Staff Details page an item opens (the staff id in `location.state`, as the Staff module reads it). */
export const STAFF_DETAILS_PATH = '/staff-details'

/** The window filter: overdue only, or due within 30, 60 or 90 days (none = overdue and the next 90 days). */
export const COMPLIANCE_WINDOW_OPTIONS = [
  { value: '1', label: 'Overdue' },
  { value: '30', label: 'Due In 30 Days' },
  { value: '60', label: 'Due In 60 Days' },
  { value: '90', label: 'Due In 90 Days' },
] as const

/** The item kind filter. */
export const COMPLIANCE_KIND_OPTIONS = [
  { value: '1', label: 'Safe Environment' },
  { value: '2', label: 'Licence' },
  { value: '3', label: 'Certification' },
  { value: '4', label: 'Catechist Certification' },
] as const

const KIND_NAMES: Readonly<Record<ComplianceItemKind, string>> = Object.freeze({ 1: 'Safe Environment', 2: 'Licence', 3: 'Certification', 4: 'Catechist Certification' })

const STATUS: Readonly<Record<ComplianceItemStatus, { label: string; tone: BadgeTone }>> = Object.freeze({
  1: { label: 'Later', tone: 'neutral' },
  2: { label: 'Due Soon', tone: 'warning' },
  3: { label: 'Overdue', tone: 'danger' },
})

/** The name of an item kind. */
export const complianceKindName = (kind: ComplianceItemKind): string => KIND_NAMES[kind]

/** The label and tone of an item status. */
export const complianceStatusOf = (status: ComplianceItemStatus) => STATUS[status]

/** The list query from the table state and the filters. */
export const toComplianceQuery = (state: TableState, window: string | null, itemKind: string | null): ComplianceRenewalQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  window: toPositiveInt(window),
  itemKind: toPositiveInt(itemKind),
})
