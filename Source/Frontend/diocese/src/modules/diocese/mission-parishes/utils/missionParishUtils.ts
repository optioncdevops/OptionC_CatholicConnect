import type { TableState } from '@app/components/dataTable'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { MissionParish, MissionParishFormValues, MissionParishInput, MissionParishLookup, MissionParishQuery, MissionParishStateOption } from '../types/MissionParish.types'

/** The routes of the mission parish screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const MISSION_PARISH_PATHS = Object.freeze({
  list: '/mission-parishes',
  add: '/add-mission-parish',
  edit: '/edit-mission-parish',
} as const)

/** The id an edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const missionParishIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** What the parish edit page passes when it opens a new mission parish: the parish to choose and the page to come back to (`{ mainParishId, returnTo, returnId }`). */
export interface MissionParishOrigin {
  mainParishId: string
  returnPath: string
  returnState: { id: number } | undefined
}

/** Reads the origin from `location.state`; without one the form starts empty and returns to the mission parish list. */
export const missionParishOriginFromState = (state: unknown): MissionParishOrigin => {
  const value = typeof state === 'object' && state !== null ? (state as Record<string, unknown>) : {}
  const returnTo = typeof value.returnTo === 'string' && value.returnTo.startsWith('/') ? value.returnTo : MISSION_PARISH_PATHS.list
  const returnId = typeof value.returnId === 'number' ? toPositiveInt(String(value.returnId)) : undefined
  return {
    mainParishId: typeof value.mainParishId === 'number' ? idToText(value.mainParishId) : '',
    returnPath: returnTo,
    returnState: returnId === undefined ? undefined : { id: returnId },
  }
}

/** The list query from the table state and the chosen parish filter (`null` = all parishes). */
export const toMissionParishQuery = (state: TableState, mainParishId: string | null): MissionParishQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  mainParishId: toPositiveInt(mainParishId),
})

/** A form list of the API as select options (the id as text). */
export const toSelectOptions = (list: readonly MissionParishLookup[]) => list.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The states of the chosen country as select options (a state belongs to one country; the API refuses the pair otherwise). */
export const toStateOptions = (states: readonly MissionParishStateOption[], countryId: string) =>
  toSelectOptions(states.filter((state) => idToText(state.countryId) === countryId))

/** A new form starts with today's dates, as the legacy form did, and, when opened from a parish, with that parish chosen. */
export const emptyMissionParish = (mainParishId = ''): MissionParishFormValues => ({
  code: '', name: '', patron: '', startedOn: todayIsoDate(), establishedOn: todayIsoDate(), addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', history: '', notes: '', mainParishId,
})

/** Fills the edit form from the API record: a missing text is an empty field, the ids become text, the dates `yyyy-MM-dd`. */
export const toFormValues = (m: MissionParish): MissionParishFormValues => ({
  code: m.code,
  name: m.name,
  patron: m.patron,
  startedOn: isoDatePart(m.startedOn),
  establishedOn: isoDatePart(m.establishedOn),
  addressLine1: m.addressLine1,
  addressLine2: m.addressLine2 ?? '',
  city: m.city,
  countryId: idToText(m.countryId),
  stateId: idToText(m.stateId),
  zipCode: formatUsZip(m.zipCode),
  mobile: formatUsPhone(m.mobile),
  landline: formatUsPhone(m.landline),
  email: m.email,
  website: m.website ?? '',
  history: m.history ?? '',
  notes: m.notes ?? '',
  mainParishId: idToText(m.mainParishId),
})

/** The body of an add or update call; the code is sent only on an add (an update never changes it). */
export const toInput = (v: MissionParishFormValues, isNew: boolean): MissionParishInput => ({
  name: v.name.trim(),
  patron: v.patron.trim(),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId) ?? 0,
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(v.landline) ?? null,
  email: v.email.trim(),
  website: emptyToUndefined(v.website) ?? null,
  history: emptyToUndefined(v.history) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
  mainParishId: toPositiveInt(v.mainParishId) ?? 0,
  ...(isNew ? { code: emptyToUndefined(v.code) ?? null } : {}),
})
