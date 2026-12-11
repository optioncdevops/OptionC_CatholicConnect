import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { FindJobsStartState, JobAlertDetail, JobAlertFormValues, JobAlertInput, JobAlertJobsQuery, JobAlertRow, JobAlertSummary } from '../types/JobAlert.types'
import type { JobSearchFilters } from '../types/JobSearch.types'
import { JOB_ALERT_FREQUENCY, JOB_ALERT_FREQUENCY_OPTIONS, JOB_ALERT_LIMITS, JOB_ALERT_STATUS_LABELS } from '../validators/JobAlert.validator'
import { INITIAL_JOB_SEARCH_FILTERS, hiringKindName, toPageQuery } from './jobSearchUtils'

/**
 * The routes of the alert pages (rule F-22: the alert id travels in `location.state`). My Profile and Job Preferences belong to other modules: they are
 * named here by route only (a module never imports another).
 */
export const JOB_ALERT_PATHS = Object.freeze({
  list: '/job-alerts',
  add: '/add-job-alert',
  edit: '/edit-job-alert',
  jobs: '/job-alert-jobs',
  find: '/jobs',
  profile: '/profile',
  preferences: '/preferences',
} as const)

/** The alert id a page received in `location.state` (`{ id }`), or `undefined`. */
export const jobAlertIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The state Alert Jobs and Edit Job Alert are opened with. */
export const toJobAlertState = (id: number): { id: number } => ({ id })

//#region Form
/** The ids of a multi-select as numbers, each once (a value that is not a positive whole number is left out). */
const toIdList = (values: readonly string[]): number[] => [...new Set(values.flatMap((value) => {
  const id = toPositiveInt(value)
  return id === undefined ? [] : [id]
}))]

/** The ids of the API as the multi-select keeps them. */
const toIdTexts = (ids: readonly number[] | null | undefined): string[] => (ids ?? []).map((id) => idToText(id)).filter((text) => text !== '')

/** A new alert: Daily, no name and no filter. */
export const emptyJobAlertForm = (): JobAlertFormValues => ({
  name: '', frequency: idToText(JOB_ALERT_FREQUENCY.daily), search: '', categoryId: '', employmentTypeIds: [], workplaceTypeIds: [], hiringKind: '', dioceseId: '',
})

/** An alert to edit as the form keeps it. */
export const toJobAlertFormValues = (alert: JobAlertDetail): JobAlertFormValues => ({
  name: alert.name,
  frequency: idToText(alert.frequency) || idToText(JOB_ALERT_FREQUENCY.daily),
  search: alert.search ?? '',
  categoryId: idToText(alert.categoryId),
  employmentTypeIds: toIdTexts(alert.employmentTypeIds),
  workplaceTypeIds: toIdTexts(alert.workplaceTypeIds),
  hiringKind: idToText(alert.hiringKind),
  dioceseId: idToText(alert.dioceseId),
})

/**
 * A new alert from the current search and filters of Find Jobs (Save As Alert): the search text (capped at 100) and the filters; Posted Within, Closing Soon
 * and the sort are not alert filters (PHASE.md JP6 D6-2) and are not carried.
 */
const toJobAlertFormFromSearch = (filters: JobSearchFilters, search: string | undefined): JobAlertFormValues => ({
  ...emptyJobAlertForm(),
  search: (emptyToUndefined(search) ?? '').slice(0, JOB_ALERT_LIMITS.search),
  categoryId: filters.categoryId,
  employmentTypeIds: [...filters.employmentTypeIds],
  workplaceTypeIds: [...filters.workplaceTypeIds],
  hiringKind: filters.hiringKind,
  dioceseId: filters.dioceseId,
})

/**
 * The state Add Job Alert is opened with by Save As Alert of Find Jobs: the search and the filters as ids (the shape of `FindJobsStartState`); Posted Within,
 * Closing Soon and the sort are not alert filters (PHASE.md JP6 D6-2) and are not carried.
 */
export const toJobAlertStartState = (filters: JobSearchFilters, search: string | undefined): FindJobsStartState => ({
  search: emptyToUndefined(search) ?? null,
  categoryId: toPositiveInt(filters.categoryId) ?? null,
  employmentTypeIds: toIdList(filters.employmentTypeIds),
  workplaceTypeIds: toIdList(filters.workplaceTypeIds),
  hiringKind: toPositiveInt(filters.hiringKind) ?? null,
  dioceseId: toPositiveInt(filters.dioceseId) ?? null,
})

/** The starting values of Add Job Alert: the search and filters of its `location.state` (Save As Alert), else an empty alert (Add Alert of the list). */
export const jobAlertFormFromState = (state: unknown): JobAlertFormValues => {
  const start = findJobsStartFromState(state)
  return start ? toJobAlertFormFromSearch(start.filters, start.search) : emptyJobAlertForm()
}

/** The body of Add / Update: the trimmed name, the frequency, and each filter or `null` / an empty list when it is not set. */
export const toJobAlertInput = (values: JobAlertFormValues): JobAlertInput => ({
  name: values.name.trim(),
  frequency: toPositiveInt(values.frequency) ?? JOB_ALERT_FREQUENCY.daily,
  search: emptyToUndefined(values.search) ?? null,
  categoryId: toPositiveInt(values.categoryId) ?? null,
  employmentTypeIds: toIdList(values.employmentTypeIds),
  workplaceTypeIds: toIdList(values.workplaceTypeIds),
  hiringKind: toPositiveInt(values.hiringKind) ?? null,
  dioceseId: toPositiveInt(values.dioceseId) ?? null,
})

/**
 * The options of a lookup with the alert's stored choice kept: a category or diocese the alert names that is not in the list any more (Find Jobs lists only
 * the dioceses that have a job the seeker may see) stays as an option under its name from the alert list, so editing the alert does not show a bare id.
 */
export const withStoredOption = (options: readonly FieldOption[], value: string, name: string | null | undefined): FieldOption[] => {
  const label = emptyToUndefined(name)
  if (value === '' || label === undefined || options.some((option) => option.value === value)) return [...options]
  return [...options, { value, label }]
}
//#endregion

//#region List
/** The word of a frequency (`Daily`, `Weekly`), or `''`. */
export const jobAlertFrequencyName = (frequency: number): string => JOB_ALERT_FREQUENCY_OPTIONS.find((option) => option.value === idToText(frequency))?.label ?? ''

/** The words of the Filters column of an alert (`"nurse" · Health · Full Time, Part Time · Parish · Diocese of X`), `Every New Job` when it has none. */
export const jobAlertFiltersText = (summary: JobAlertSummary | null | undefined): string => {
  const search = emptyToUndefined(summary?.search)
  const parts = [
    search ? `"${search}"` : '',
    summary?.categoryName ?? '',
    (summary?.employmentTypeNames ?? []).join(', '),
    (summary?.workplaceTypeNames ?? []).join(', '),
    summary?.hiringKind ? hiringKindName(summary.hiringKind) : '',
    summary?.dioceseName ?? '',
  ].map((part) => part.trim()).filter((part) => part !== '')
  return parts.length > 0 ? parts.join(' · ') : JOB_ALERT_STATUS_LABELS.noFilters
}

/** The status of an alert: its words and the badge tone. */
export const jobAlertStatus = (row: JobAlertRow): { label: string; tone: 'success' | 'neutral' | 'warning' } => {
  if (row.pausedBySystem) return { label: JOB_ALERT_STATUS_LABELS.pausedBySystem, tone: 'warning' }
  return row.isPaused ? { label: JOB_ALERT_STATUS_LABELS.paused, tone: 'neutral' } : { label: JOB_ALERT_STATUS_LABELS.active, tone: 'success' }
}

/** A run time of the list (UTC instant) as display text, `''` when there is none. */
export const jobAlertRunText = (value: string | null): string => (value ? formatUtcDateTime(value) : '')

/** The row id of the table. */
export const jobAlertRowId = (row: JobAlertRow): string => idToText(row.id)

/** True when the seeker has the most alerts the API allows (Add Alert is disabled). */
export const isJobAlertLimitReached = (rows: readonly JobAlertRow[] | undefined): boolean => (rows?.length ?? 0) >= JOB_ALERT_LIMITS.alertsMax

/** The query of Alert Jobs (at most 50 a page). */
export const toJobAlertJobsQuery = (id: number, state: TableState): JobAlertJobsQuery => ({ id, ...toPageQuery(state) })
//#endregion

//#region Find Jobs
/** The state Find Jobs is opened with by Show In Find Jobs: the alert's search and filters. */
export const toFindJobsStartState = (alert: JobAlertDetail): FindJobsStartState => ({
  search: emptyToUndefined(alert.search) ?? null,
  categoryId: alert.categoryId,
  employmentTypeIds: [...alert.employmentTypeIds],
  workplaceTypeIds: [...alert.workplaceTypeIds],
  hiringKind: alert.hiringKind,
  dioceseId: alert.dioceseId,
})

/** A list of ids read from an unknown value (only positive whole numbers kept). */
const idsFromUnknown = (value: unknown): number[] => (Array.isArray(value) ? value.flatMap((item) => (typeof item === 'number' ? [toPositiveInt(String(item))].filter((id): id is number => id !== undefined) : [])) : [])

/** One id read from an unknown value, or `''`. */
const idTextFromUnknown = (value: unknown): string => (typeof value === 'number' ? idToText(toPositiveInt(String(value))) : '')

/**
 * The starting search and filters of Find Jobs from its `location.state` (Show In Find Jobs), or `undefined` when it was opened without them (the menu, a
 * link). Values that are not ids are ignored.
 */
export const findJobsStartFromState = (state: unknown): { filters: JobSearchFilters; search: string } | undefined => {
  if (typeof state !== 'object' || state === null || !('employmentTypeIds' in state)) return undefined
  const start = state as Partial<Record<keyof FindJobsStartState, unknown>>
  return {
    search: typeof start.search === 'string' ? start.search.trim().slice(0, JOB_ALERT_LIMITS.search) : '',
    filters: {
      ...INITIAL_JOB_SEARCH_FILTERS,
      categoryId: idTextFromUnknown(start.categoryId),
      employmentTypeIds: toIdTexts(idsFromUnknown(start.employmentTypeIds)),
      workplaceTypeIds: toIdTexts(idsFromUnknown(start.workplaceTypeIds)),
      hiringKind: idTextFromUnknown(start.hiringKind),
      dioceseId: idTextFromUnknown(start.dioceseId),
    },
  }
}
//#endregion
