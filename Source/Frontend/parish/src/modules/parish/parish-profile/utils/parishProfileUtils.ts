import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { ParishClergyMember, ParishProfile, ParishProfileFormValues, ParishProfileUpdateInput, PastorHistoryQuery } from '../types/ParishProfile.types'

/** The role ids of the clergy as `dbo.Role` seeds them: 6 Pastor, 11 Associate Pastor, 12 Assistant Pastor (the parish priest is a role-6 person flagged `isParishPriest`). */
export const PASTOR_ROLE_ID = 6
export const ASSOCIATE_PASTOR_ROLE_ID = 11
export const ASSISTANT_PASTOR_ROLE_ID = 12

/** The badge tone of a clergy member: the parish priest stands out, the pastors next, then the associates, the assistants plain. */
export const clergyRoleTone = (member: Pick<ParishClergyMember, 'roleId' | 'isParishPriest'>): BadgeTone => {
  if (member.isParishPriest) return 'primary'
  if (member.roleId === PASTOR_ROLE_ID) return 'success'
  return member.roleId === ASSOCIATE_PASTOR_ROLE_ID ? 'info' : 'neutral'
}

/** The address of the parish on one line (the filled parts of the two lines, the city, the state, the zip code and the country), or `-`. */
export const parishAddressLine = (parish: ParishProfile): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName])

/** An empty edit form (shown until the profile arrives). */
export const emptyParishProfile = (): ParishProfileFormValues => ({
  name: '', patron: '', startedOn: '', establishedOn: '', addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', landmark: '', history: '', notes: '', vicariateId: '', pastorId: '', pastorIds: [], associatePastorIds: [], assistantPastorIds: [], logo: [], removeLogo: false,
})

/** The ids (as text) of the clergy rows of one role; the parish priest is never one of them. */
const clergyIdsOf = (clergy: Pick<ParishClergyMember, 'userId' | 'roleId' | 'isParishPriest'>[], roleId: number): string[] =>
  clergy.filter((member) => !member.isParishPriest && member.roleId === roleId).map((member) => idToText(member.userId))

/** Fills the edit form from the profile: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`, the clergy by role. */
export const toFormValues = (parish: ParishProfile, clergy: Pick<ParishClergyMember, 'userId' | 'roleId' | 'isParishPriest'>[]): ParishProfileFormValues => ({
  name: parish.name,
  patron: parish.patron,
  startedOn: isoDatePart(parish.startedOn),
  establishedOn: isoDatePart(parish.establishedOn),
  addressLine1: parish.addressLine1,
  addressLine2: parish.addressLine2 ?? '',
  city: parish.city,
  countryId: idToText(parish.countryId),
  stateId: idToText(parish.stateId),
  zipCode: formatUsZip(parish.zipCode),
  mobile: formatUsPhone(parish.mobile),
  landline: formatUsPhone(parish.landline),
  email: parish.email,
  website: parish.website ?? '',
  landmark: parish.landmark ?? '',
  history: parish.history ?? '',
  notes: parish.notes ?? '',
  vicariateId: idToText(parish.vicariateId),
  pastorId: idToText(parish.pastorId),
  pastorIds: clergyIdsOf(clergy, PASTOR_ROLE_ID),
  associatePastorIds: clergyIdsOf(clergy, ASSOCIATE_PASTOR_ROLE_ID),
  assistantPastorIds: clergyIdsOf(clergy, ASSISTANT_PASTOR_ROLE_ID),
  logo: [],
  removeLogo: false,
})

/** The ids of a multi select as numbers (a value that is not an id is left out). */
const toIds = (values: string[]): number[] => values.flatMap((value) => toPositiveInt(value) ?? [])

/** The body of a save: the trimmed texts, the ids as numbers (a blank select is left out), the first chosen logo as a file; `removeLogo` only when no new logo is sent. */
export const toUpdateInput = (v: ParishProfileFormValues): ParishProfileUpdateInput => ({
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
  landmark: emptyToUndefined(v.landmark),
  history: emptyToUndefined(v.history),
  notes: emptyToUndefined(v.notes),
  vicariateId: toPositiveInt(v.vicariateId),
  pastorId: toPositiveInt(v.pastorId),
  pastorIds: toIds(v.pastorIds),
  associatePastorIds: toIds(v.associatePastorIds),
  assistantPastorIds: toIds(v.assistantPastorIds),
  logo: v.logo[0],
  removeLogo: v.removeLogo && v.logo.length === 0,
})

/** The starting state of the Pastor History grid: the newest posting first. */
export const INITIAL_PASTOR_HISTORY_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'dateFrom', desc: true }] }

/** The table state as the API's query (`GetPastorHistory`): the column id is the sort key. */
export const toPastorHistoryQuery = (state: TableState): PastorHistoryQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})
