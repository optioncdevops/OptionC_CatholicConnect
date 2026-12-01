import type { TableState } from '@app/components/dataTable'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { MissionParish, MissionParishFormValues, MissionParishInput, MissionParishQuery, MissionParishSetting, MissionParishUpdateInput } from '../types/MissionParish.types'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const missionParishIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toMissionParishQuery = (state: TableState): MissionParishQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A new form: nothing typed, the country and state of the main parish chosen (the legacy showed the main parish's); the dates stay empty. */
export const emptyMissionParish = (setting?: MissionParishSetting): MissionParishFormValues => ({
  code: '', name: '', patron: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '',
  countryId: idToText(setting?.mainParishCountryId), stateId: idToText(setting?.mainParishStateId), zipCode: '',
  mobile: '', landline: '', email: '', website: '', history: '', notes: '',
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`. */
export const toFormValues = (mission: MissionParish): MissionParishFormValues => ({
  code: mission.code,
  name: mission.name,
  patron: mission.patron,
  startedOn: isoDatePart(mission.startedOn),
  establishedOn: isoDatePart(mission.establishedOn),
  addressLine1: mission.addressLine1,
  addressLine2: mission.addressLine2 ?? '',
  city: mission.city,
  countryId: idToText(mission.countryId),
  stateId: idToText(mission.stateId),
  zipCode: formatUsZip(mission.zipCode),
  mobile: formatUsPhone(mission.mobile),
  landline: formatUsPhone(mission.landline),
  email: mission.email,
  website: mission.website ?? '',
  history: mission.history ?? '',
  notes: mission.notes ?? '',
})

/** The place fields both calls send: the trimmed texts, the ids as numbers (a blank select is left out), blank optional texts left out. */
const toPlaceInput = (v: MissionParishFormValues): Omit<MissionParishInput, 'code'> => ({
  name: v.name.trim(),
  patron: v.patron.trim(),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  mobile: v.mobile.trim(),
  landline: emptyToUndefined(v.landline),
  email: v.email.trim(),
  website: emptyToUndefined(v.website),
  history: emptyToUndefined(v.history),
  notes: emptyToUndefined(v.notes),
})

/** The body of an add: the place fields and the typed code (left out when blank; the API generates one when the diocese does). */
export const toInput = (v: MissionParishFormValues): MissionParishInput => ({ ...toPlaceInput(v), code: emptyToUndefined(v.code) })

/** The body of an update: the place fields plus the id (the code never changes). */
export const toUpdateInput = (id: number, v: MissionParishFormValues): MissionParishUpdateInput => ({ ...toPlaceInput(v), id })
