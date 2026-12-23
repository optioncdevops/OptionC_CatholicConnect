import type { TableState } from '@app/components/dataTable'
import { formatDate, isoDatePart, isoYear, localToUtcInstant, todayIsoDate, utcInstantToLocal } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CircularAcknowledgmentQuery, CircularDetail, CircularFile, CircularFilters, CircularFormValues, CircularInput, CircularLookup, CircularQuery, CircularRow,
  CircularSupersedeOption, CircularUpdateInput,
} from '../types/Circular.types'
import {
  CIRCULAR_ACKNOWLEDGMENT_STATUS, CIRCULAR_ACKNOWLEDGMENT_STATUS_OPTIONS, CIRCULAR_FILE_KIND, CIRCULAR_STATUS, CIRCULAR_STATUS_OPTIONS, CIRCULAR_YEAR_COUNT,
  acknowledgmentDueDateError,
} from '../validators/Circular.validator'

/** The Circulars list (menu feature Circulars): the route path the access rights are read for. */
export const CIRCULARS_PATH = '/circulars'

/** The Data Acquisition page: its write right lets the person add an issuer or a category through the + of a select. */
export const DATA_ACQUISITION_PATH = '/data-acquisition'

/** The id the edit, view and report screens received in `location.state` (`{ id }`), or `undefined`. */
export const circularIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The filters of a new list: every value. */
export const INITIAL_CIRCULAR_FILTERS: CircularFilters = Object.freeze({ categoryId: '', year: '', status: '' })

/** The query of the grid: the table state and the filters. */
export const toCircularQuery = (filters: CircularFilters, state: TableState): CircularQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  year: toPositiveInt(filters.year),
  status: toPositiveInt(filters.status),
})

/** The query of the acknowledgment report: the circular, the table state and the status filter (`''` every status). */
export const toAcknowledgmentQuery = (circularId: number, status: string, state: TableState): CircularAcknowledgmentQuery => ({
  circularId,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(status),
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

/** The Acknowledgment column of a row in the Diocese portal: `n / m` parishes for a circular that requires it, otherwise `-`. */
export const circularAcknowledgmentText = (row: Pick<CircularRow, 'isAcknowledgmentRequired' | 'acknowledgedCount' | 'targetCount'>): string =>
  (row.isAcknowledgmentRequired ? `${intToText(row.acknowledgedCount)} / ${intToText(row.targetCount)}` : '-')

/** The word of a report status (`Acknowledged`, `Pending`, `Overdue`), or `-`. */
export const acknowledgmentStatusName = (status: number): string => CIRCULAR_ACKNOWLEDGMENT_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? '-'

/** The badge tone of a report status. */
export const acknowledgmentStatusTone = (status: number): 'success' | 'warning' | 'danger' => {
  const value = idToText(status)
  if (value === CIRCULAR_ACKNOWLEDGMENT_STATUS.acknowledged) return 'success'
  if (value === CIRCULAR_ACKNOWLEDGMENT_STATUS.overdue) return 'danger'
  return 'warning'
}

/** A new form: a draft, no acknowledgment, not featured, for all parishes and every role. */
export const emptyCircular = (): CircularFormValues => ({
  circularNumber: '', title: '', issueDate: '', issuedById: '', categoryId: '', languageId: '', shortDescription: '', content: '', effectiveDate: '', readOutInstruction: '',
  supersedesId: '', isAcknowledgmentRequired: false, acknowledgmentDueDate: '', status: CIRCULAR_STATUS.draft, publishAt: '', expiresAt: '', isFeatured: false,
  allParishes: true, parishIds: [], roleIds: [],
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
    isAcknowledgmentRequired: item.isAcknowledgmentRequired,
    acknowledgmentDueDate: isoDatePart(item.acknowledgmentDueDate),
    status: idToText(item.status),
    publishAt: utcInstantToLocal(item.publishAt),
    expiresAt: utcInstantToLocal(item.expiresAt),
    isFeatured: item.isFeatured,
    allParishes: item.allParishes,
    parishIds: detail.parishes.map((parish) => idToText(parish.id)),
    roleIds: detail.roles.map((role) => idToText(role.id)),
  }
}

/** An optional text as the API reads it: trimmed, or null when blank. */
const textOrNull = (value: string): string | null => emptyToUndefined(value) ?? null

/** The ids of a multi-select as numbers. */
const toIds = (values: string[]): number[] => values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined)

/**
 * The JSON body of an add; the due date is sent only when acknowledgment is required, the parishes only when All Parishes is off. The acknowledgment is hidden unless the
 * status is Published: a complete one is kept for the publish, an incomplete one is not sent, so a field the person cannot see never refuses the save.
 */
export const toCircularInput = (v: CircularFormValues): CircularInput => {
  const isAcknowledgmentRequired = v.isAcknowledgmentRequired && acknowledgmentDueDateError(v) === undefined
  return {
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
    isAcknowledgmentRequired,
    acknowledgmentDueDate: isAcknowledgmentRequired ? textOrNull(v.acknowledgmentDueDate) : null,
    supersedesId: toPositiveInt(v.supersedesId) ?? null,
    status: toPositiveInt(v.status) ?? 0,
    publishAt: localToUtcInstant(v.publishAt) ?? '',
    expiresAt: localToUtcInstant(v.expiresAt) ?? null,
    isFeatured: v.isFeatured,
    allParishes: v.allParishes,
    parishIds: v.allParishes ? [] : toIds(v.parishIds),
    roleIds: toIds(v.roleIds),
  }
}

/**
 * Whether a save keeps the circular a Draft until its picked file is uploaded: Published is chosen and no circular file is stored yet. The server refuses a Published
 * circular without its file on SaveCircular and UpdateCircular, and SetCircularStatus only withdraws and republishes, so the publish is a second UpdateCircular.
 */
export const publishesAfterUpload = (status: string, hasStoredFile: boolean): boolean => status === CIRCULAR_STATUS.published && !hasStoredFile

/** The form values with the Draft status (the first save of a circular published after its file is uploaded). */
export const asDraftCircular = (v: CircularFormValues): CircularFormValues => ({ ...v, status: CIRCULAR_STATUS.draft })

/** The JSON body of an update. */
export const toCircularUpdateInput = (id: number, v: CircularFormValues): CircularUpdateInput => ({ ...toCircularInput(v), id })
