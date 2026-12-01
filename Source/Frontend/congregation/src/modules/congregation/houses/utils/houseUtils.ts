import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import type { TableState } from '@app/components/dataTable'
import { toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { HouseDetail, HouseFields, HouseFormValues, HouseLookupOption, HouseParishOption, HousePresenceOption, HouseQuery } from '../types/House.types'

/** The routes of the module; the house id travels in `location.state` (rule F-22). */
export const HOUSE_PATHS = Object.freeze({
  list: '/houses',
  add: '/add-house',
  edit: '/edit-house',
} as const)

/** The house id a screen received in `location.state` (`{ id }`), or `undefined`. */
export const houseIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The Active filter of the list. */
export const ACTIVE_OPTIONS = Object.freeze([{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }] as const)

/** Lookup rows (house types) as select options. */
export const toLookupOptions = (rows: readonly HouseLookupOption[]) => rows.map((row) => ({ value: String(row.id), label: row.name }))

/** Parishes as select options ("Name, City"). */
export const toParishOptions = (parishes: readonly HouseParishOption[]) => parishes.map((parish) => ({ value: String(parish.id), label: joinFilled([parish.name, parish.city]) }))

/** Presences as select options (the diocese name). */
export const toPresenceOptions = (presences: readonly HousePresenceOption[]) => presences.map((presence) => ({ value: String(presence.id), label: presence.dioceseName }))

/** The query of the list. */
export const toHouseQuery = (state: TableState, presenceId: string | null, active: string | null): HouseQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  presenceId: toPositiveInt(presenceId),
  isActive: active === null ? undefined : active === 'true',
})

/** The empty house form. */
export const EMPTY_HOUSE: HouseFormValues = Object.freeze({
  presenceId: '', name: '', houseTypeId: '', parishId: '', bishopConsentOn: '', establishedOn: '', closedOn: '', addressLine1: '', addressLine2: '', city: '', zipCode: '', phone: '', email: '', notes: '', isActive: true,
})

/** The house form from the API row. */
export const toHouseFormValues = (house: HouseDetail): HouseFormValues => ({
  presenceId: idToText(house.presenceId),
  name: house.name,
  houseTypeId: idToText(house.houseTypeId),
  parishId: idToText(house.parishId),
  bishopConsentOn: toInputDate(house.bishopConsentOn),
  establishedOn: toInputDate(house.establishedOn),
  closedOn: toInputDate(house.closedOn),
  addressLine1: house.addressLine1 ?? '',
  addressLine2: house.addressLine2 ?? '',
  city: house.city ?? '',
  zipCode: formatUsZip(house.zipCode),
  phone: formatUsPhone(house.phone),
  email: house.email ?? '',
  notes: house.notes ?? '',
  isActive: house.isActive,
})

/** The fields of a house save; the country and state of an edited house are kept as they were read (the form does not edit them). */
export const toHouseFields = (values: HouseFormValues, existing?: HouseDetail): HouseFields => ({
  name: values.name.trim(),
  houseTypeId: toPositiveInt(values.houseTypeId) ?? 0,
  parishId: toPositiveInt(values.parishId) ?? null,
  bishopConsentOn: emptyToUndefined(values.bishopConsentOn) ?? null,
  establishedOn: emptyToUndefined(values.establishedOn) ?? null,
  closedOn: emptyToUndefined(values.closedOn) ?? null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  stateId: existing?.stateId ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: existing?.countryId ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  email: emptyToUndefined(values.email) ?? null,
  notes: emptyToUndefined(values.notes) ?? null,
  isActive: values.isActive,
})
