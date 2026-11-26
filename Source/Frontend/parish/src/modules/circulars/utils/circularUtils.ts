import type { TableState } from '@app/components/dataTable'
import { formatDate, isoDatePart, isoYear, localToUtcInstant, todayIsoDate, utcInstantToLocal } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CircularDetail, CircularFile, CircularFilters, CircularFormValues, CircularInput, CircularLookup, CircularQuery, CircularRow, CircularSupersedeOption, CircularUpdateInput,
} from '../types/Circular.types'
import { CIRCULAR_FILE_KIND, CIRCULAR_STATUS, CIRCULAR_STATUS_OPTIONS, CIRCULAR_YEAR_COUNT } from '../validators/Circular.validator'

/** The Circulars list (menu feature Circulars): the route path the access rights are read for. */
export const CIRCULARS_PATH = '/circulars'

/** The id the edit and view screens received in `location.state` (`{ id }`), or `undefined`. */
export const circularIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The filters of a new list: every circular of both sources. */
export const INITIAL_CIRCULAR_FILTERS: CircularFilters = Object.freeze({
  categoryId: '', issuedById: '', year: '', status: '', languageId: '', featured: '', source: '0', pendingAcknowledgment: false,
})

/** The filters of the list's More Filters drawer; the others stay above the table. */
export const CIRCULAR_MORE_FILTER_KEYS = Object.freeze(['categoryId', 'issuedById', 'year', 'languageId', 'featured'] as const)

/** How many More Filters differ from their defaults (the count on the More Filters button). */
export const countMoreCircularFilters = (filters: CircularFilters): number => CIRCULAR_MORE_FILTER_KEYS.filter((key) => filters[key] !== INITIAL_CIRCULAR_FILTERS[key]).length

/** The filters with the More Filters back at their defaults; the filters above the table are kept. */
export const clearMoreCircularFilters = (filters: CircularFilters): CircularFilters =>
  CIRCULAR_MORE_FILTER_KEYS.reduce<CircularFilters>((next, key) => ({ ...next, [key]: INITIAL_CIRCULAR_FILTERS[key] }), filters)

/** The query of the grid: the table state and the filters. */
export const toCircularQuery = (filters: CircularFilters, state: TableState): CircularQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  issuedById: toPositiveInt(filters.issuedById),
  year: toPositiveInt(filters.year),
  status: toPositiveInt(filters.status),
  languageId: toPositiveInt(filters.languageId),
  isFeatured: filters.featured === '' ? undefined : filters.featured === 'true',
  source: toNumberOrUndefined(filters.source) ?? 0,
  pendingAcknowledgment: filters.pendingAcknowledgment ? true : undefined,
})

/** The options of a lookup select. */
export const lookupOptions = (items: CircularLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The options of the Year filter: the current year and the years before it, latest first. */
export const circularYearOptions = () => {
  const current = isoYear(todayIsoDate()) ?? 0
  return Array.from({ length: CIRCULAR_YEAR_COUNT }, (_, index) => intToText(current - index)).filter((year) => year !== '').map((year) => ({ value: year, label: year }))
}

/** The word of a status (`Draft`, `Published`, `Withdrawn`), or `-`. */
export const circularStatusName = (status: number): string => CIRCULAR_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? '-'

/** The badge tone of a status. */
export const circularStatusTone = (status: number): 'success' | 'neutral' | 'warning' => {
  const value = idToText(status)
  if (value === CIRCULAR_STATUS.published) return 'success'
  if (value === CIRCULAR_STATUS.withdrawn) return 'warning'
  return 'neutral'
}

/** Whether a circular is withdrawn (no longer acknowledgeable; Republish is offered instead of Withdraw). */
export const isWithdrawnCircular = (status: number): boolean => idToText(status) === CIRCULAR_STATUS.withdrawn

/** Whether a circular is published (Withdraw is offered). */
export const isPublishedCircular = (status: number): boolean => idToText(status) === CIRCULAR_STATUS.published

/** The status Withdraw or Republish sends: Withdrawn for a published circular, Published for a withdrawn one. */
export const toggledCircularStatus = (status: number): number => toPositiveInt(isWithdrawnCircular(status) ? CIRCULAR_STATUS.published : CIRCULAR_STATUS.withdrawn) ?? 0

/** The heading line of a circular: `2026/014 | 11/24/2026`, or the date alone while it has no number. */
export const circularIssueText = (circularNumber: string | null, issueDate: string): string => joinFilled([circularNumber, formatDate(issueDate)], ' | ')

/** The circular file (kind 2), when there is one. */
export const circularFileOf = (files: CircularFile[]): CircularFile | undefined => files.find((file) => file.kind === CIRCULAR_FILE_KIND.circularFile)

/** The attachments (kind 1), in the order they were added. */
export const attachmentsOf = (files: CircularFile[]): CircularFile[] => files.filter((file) => file.kind === CIRCULAR_FILE_KIND.attachment).sort((a, b) => a.id - b.id)

/** The label of a circular in the Supersedes select: `2026/014 - Lenten Regulations`. */
export const supersedeOptionLabel = (option: Pick<CircularSupersedeOption, 'circularNumber' | 'title'>): string => joinFilled([option.circularNumber, option.title], ' - ')

/** The acknowledgment badges of the Parish portal by the server's `acknowledgmentStatus` (1 Acknowledged, 2 Pending, 3 Overdue; 0 none): the server decides Overdue. */
const ACKNOWLEDGMENT_STATE: Readonly<Record<number, { label: string; tone: 'success' | 'warning' | 'danger' }>> = Object.freeze({
  1: { label: 'Acknowledged', tone: 'success' },
  2: { label: 'Pending', tone: 'warning' },
  3: { label: 'Overdue', tone: 'danger' },
})

/** The acknowledgment of a row in the Parish portal, as the server states it; `undefined` when the circular needs none. */
export const circularAcknowledgmentState = (row: Pick<CircularRow, 'acknowledgmentStatus'>): { label: string; tone: 'success' | 'warning' | 'danger' } | undefined => ACKNOWLEDGMENT_STATE[row.acknowledgmentStatus]

/** A new form: a draft, not featured, every role of the parish. */
export const emptyCircular = (): CircularFormValues => ({
  circularNumber: '', title: '', issueDate: '', issuedById: '', categoryId: '', languageId: '', shortDescription: '', content: '', effectiveDate: '', readOutInstruction: '',
  supersedesId: '', status: CIRCULAR_STATUS.draft, publishAt: '', expiresAt: '', isFeatured: false, roleIds: [],
})

/** Fills the edit form from the API answer. */
export const toCircularFormValues = (detail: CircularDetail): CircularFormValues => {
  const { item } = detail
  return {
    circularNumber: item.circularNumber,
    title: item.title,
    issueDate: isoDatePart(item.issueDate),
    issuedById: idToText(item.issuedById),
    categoryId: idToText(item.categoryId),
    languageId: idToText(item.languageId),
    shortDescription: item.shortDescription,
    content: item.content ?? '',
    effectiveDate: isoDatePart(item.effectiveDate),
    readOutInstruction: item.readOutInstruction ?? '',
    supersedesId: idToText(item.supersedesId),
    status: idToText(item.status),
    publishAt: utcInstantToLocal(item.publishAt),
    expiresAt: utcInstantToLocal(item.expiresAt),
    isFeatured: item.isFeatured,
    roleIds: detail.roles.map((role) => idToText(role.id)),
  }
}

/** An optional text as the API reads it: trimmed, or null when blank. */
const textOrNull = (value: string): string | null => emptyToUndefined(value) ?? null

/** The ids of a multi-select as numbers. */
const toIds = (values: string[]): number[] => values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined)

/** The JSON body of an add. A parish circular has no acknowledgment and never targets parishes (the Parish API clears and ignores those fields). */
export const toCircularInput = (v: CircularFormValues): CircularInput => ({
  circularNumber: textOrNull(v.circularNumber),
  title: v.title.trim(),
  issueDate: v.issueDate,
  issuedById: toPositiveInt(v.issuedById) ?? 0,
  categoryId: toPositiveInt(v.categoryId) ?? 0,
  languageId: toPositiveInt(v.languageId) ?? null,
  shortDescription: v.shortDescription.trim(),
  content: textOrNull(v.content),
  effectiveDate: textOrNull(v.effectiveDate),
  readOutInstruction: textOrNull(v.readOutInstruction),
  isAcknowledgmentRequired: false,
  acknowledgmentDueDate: null,
  supersedesId: toPositiveInt(v.supersedesId) ?? null,
  status: toPositiveInt(v.status) ?? 0,
  publishAt: localToUtcInstant(v.publishAt) ?? '',
  expiresAt: localToUtcInstant(v.expiresAt) ?? null,
  isFeatured: v.isFeatured,
  allParishes: false,
  parishIds: [],
  roleIds: toIds(v.roleIds),
})

/** The JSON body of an update. */
export const toCircularUpdateInput = (id: number, v: CircularFormValues): CircularUpdateInput => ({ ...toCircularInput(v), id })
