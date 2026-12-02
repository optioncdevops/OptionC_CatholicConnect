import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import type { TableState } from '@app/components/dataTable'
import { toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { WorkDetail, WorkFields, WorkFormValues, WorkLookupOption, WorkParishOption, WorkPresenceOption, WorkQuery } from '../types/Work.types'

/** The routes of the module; the work id travels in `location.state` (rule F-22). */
export const WORK_PATHS = Object.freeze({
  list: '/works',
  add: '/add-work',
  edit: '/edit-work',
} as const)

/** The work id a screen received in `location.state` (`{ id }`), or `undefined`. */
export const workIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The Active filter of the list. */
export const ACTIVE_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }] as const)

/** Lookup rows (work types) as select options. */
export const toLookupOptions = (rows: readonly WorkLookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/** Parishes as select options ("Name, City"). */
export const toParishOptions = (parishes: readonly WorkParishOption[]) => parishes.map((parish) => ({ value: String(parish.id), label: joinFilled([parish.name, parish.city]) }))

/** Presences as select options (the diocese name). */
export const toPresenceOptions = (presences: readonly WorkPresenceOption[]) => presences.map((presence) => ({ value: String(presence.id), label: presence.dioceseName }))

/** The query of the list. */
export const toWorkQuery = (state: TableState, presenceId: string | null, workTypeId: string | null, active: string | null): WorkQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  presenceId: toPositiveInt(presenceId),
  workTypeId: toPositiveInt(workTypeId),
  isActive: active === null ? undefined : active === 'true',
})

/** The empty work form. */
export const EMPTY_WORK: WorkFormValues = Object.freeze({
  presenceId: '', name: '', workTypeId: '', parishId: '', startedOn: '', endedOn: '', addressLine1: '', addressLine2: '', city: '', zipCode: '', phone: '', email: '', website: '', notes: '', isActive: true,
})

/** The work form from the API row. */
export const toWorkFormValues = (work: WorkDetail): WorkFormValues => ({
  presenceId: idToText(work.presenceId),
  name: work.name,
  workTypeId: idToText(work.workTypeId),
  parishId: idToText(work.parishId),
  startedOn: toInputDate(work.startedOn),
  endedOn: toInputDate(work.endedOn),
  addressLine1: work.addressLine1 ?? '',
  addressLine2: work.addressLine2 ?? '',
  city: work.city ?? '',
  zipCode: formatUsZip(work.zipCode),
  phone: formatUsPhone(work.phone),
  email: work.email ?? '',
  website: work.website ?? '',
  notes: work.notes ?? '',
  isActive: work.isActive,
})

/** The fields of a work save; the country and state of an edited work are kept as they were read. */
export const toWorkFields = (values: WorkFormValues, existing?: WorkDetail): WorkFields => ({
  name: values.name.trim(),
  workTypeId: toPositiveInt(values.workTypeId) ?? 0,
  parishId: toPositiveInt(values.parishId) ?? null,
  startedOn: emptyToUndefined(values.startedOn) ?? null,
  endedOn: emptyToUndefined(values.endedOn) ?? null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  stateId: existing?.stateId ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: existing?.countryId ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  email: emptyToUndefined(values.email) ?? null,
  website: emptyToUndefined(values.website) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
  isActive: values.isActive,
})
