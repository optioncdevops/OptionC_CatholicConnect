import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Family, FamilyBulkFormValues, FamilyBulkUpdateInput, FamilyFormValues, FamilyInput, FamilyMemberFormValues, FamilyMemberInput, FamilyQuery,
  FamilySetting, FamilyTransferFormValues, FamilyTransferInput, FamilyUpdateInput, LookupOption,
} from '../types/Family.types'

/** The id the edit and history screens received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const familyIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toFamilyQuery = (state: TableState): FamilyQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The tone of the status badge: green when active, grey when inactive. */
export const familyStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** A new family form: nothing typed, the country and state of the parish chosen (the legacy showed the parish's), the mailing address the physical one, active. */
export const emptyFamily = (setting?: FamilySetting): FamilyFormValues => ({
  code: '', name: '', homePhone: '', email: '', missionParishId: '', baseCommunityId: '', headMemberId: '',
  addressLine1: '', addressLine2: '', city: '', countryId: idToText(setting?.parishCountryId), stateId: idToText(setting?.parishStateId), zipCode: '',
  isMailingSameAsPhysical: true, mailingAddressLine1: '', mailingAddressLine2: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '',
  isActive: true,
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects. */
export const toFamilyFormValues = (family: Family): FamilyFormValues => ({
  code: family.code,
  name: family.name,
  homePhone: formatUsPhone(family.homePhone),
  email: family.email,
  missionParishId: idToText(family.missionParishId),
  baseCommunityId: idToText(family.baseCommunityId),
  headMemberId: idToText(family.headMemberId),
  addressLine1: family.addressLine1,
  addressLine2: family.addressLine2 ?? '',
  city: family.city,
  countryId: idToText(family.countryId),
  stateId: idToText(family.stateId),
  zipCode: formatUsZip(family.zipCode),
  isMailingSameAsPhysical: family.isMailingSameAsPhysical,
  mailingAddressLine1: family.mailingAddressLine1 ?? '',
  mailingAddressLine2: family.mailingAddressLine2 ?? '',
  mailingCity: family.mailingCity ?? '',
  mailingCountryId: idToText(family.mailingCountryId),
  mailingStateId: idToText(family.mailingStateId),
  mailingZipCode: formatUsZip(family.mailingZipCode),
  isActive: family.isActive,
})

/** The family fields both calls send: the trimmed texts, the ids as numbers (a blank select is left out), the mailing fields only when they differ. */
const toFamilyBaseInput = (v: FamilyFormValues) => ({
  name: v.name.trim(),
  homePhone: v.homePhone.trim(),
  email: v.email.trim(),
  missionParishId: toPositiveInt(v.missionParishId),
  baseCommunityId: toPositiveInt(v.baseCommunityId),
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  isMailingSameAsPhysical: v.isMailingSameAsPhysical,
  mailingAddressLine1: v.isMailingSameAsPhysical ? undefined : emptyToUndefined(v.mailingAddressLine1),
  mailingAddressLine2: v.isMailingSameAsPhysical ? undefined : emptyToUndefined(v.mailingAddressLine2),
  mailingCity: v.isMailingSameAsPhysical ? undefined : emptyToUndefined(v.mailingCity),
  mailingStateId: v.isMailingSameAsPhysical ? undefined : toPositiveInt(v.mailingStateId),
  mailingZipCode: v.isMailingSameAsPhysical ? undefined : emptyToUndefined(v.mailingZipCode),
  mailingCountryId: v.isMailingSameAsPhysical ? undefined : toPositiveInt(v.mailingCountryId),
  isActive: v.isActive,
})

/** A new member dialog: nothing typed, not the head, no sign-in access. */
export const emptyFamilyMember = (): FamilyMemberFormValues => ({
  code: '', prefixId: '', firstName: '', middleName: '', lastName: '', dateOfBirth: '', gender: '', isHispanic: '',
  ethnicityId: '', relationshipTypeId: '', email: '', mobile: '', bloodGroupId: '', maritalStatus: '',
  isHead: false, hasPortalAccess: false, loginEmail: '', password: '',
})

/** One member of the add body from the dialog values: the trimmed texts, the selects as numbers, the sign-in values only with access. */
export const toFamilyMemberInput = (v: FamilyMemberFormValues): FamilyMemberInput => ({
  code: emptyToUndefined(v.code),
  prefixId: toPositiveInt(v.prefixId),
  firstName: v.firstName.trim(),
  middleName: emptyToUndefined(v.middleName),
  lastName: v.lastName.trim(),
  dateOfBirth: v.dateOfBirth,
  gender: Number(v.gender),
  isHispanic: v.isHispanic === '' ? undefined : v.isHispanic === '1',
  ethnicityId: toPositiveInt(v.ethnicityId) ?? 0,
  relationshipTypeId: toPositiveInt(v.relationshipTypeId) ?? 0,
  email: emptyToUndefined(v.email),
  mobile: v.mobile.trim(),
  bloodGroupId: toPositiveInt(v.bloodGroupId) ?? 0,
  maritalStatus: toPositiveInt(v.maritalStatus),
  isHead: v.isHead,
  hasPortalAccess: v.hasPortalAccess,
  loginEmail: v.hasPortalAccess ? emptyToUndefined(v.loginEmail) : undefined,
  password: v.hasPortalAccess ? emptyToUndefined(v.password) : undefined,
})

/** The body of an add: the family fields, the typed code (left out when blank; the API generates one when the parish does) and the members of the dialog. */
export const toFamilyInput = (v: FamilyFormValues, members: FamilyMemberFormValues[]): FamilyInput => ({
  ...toFamilyBaseInput(v),
  code: emptyToUndefined(v.code),
  members: members.map(toFamilyMemberInput),
})

/** The body of an update: the family fields plus the id and the head (the code never changes). */
export const toFamilyUpdateInput = (id: number, v: FamilyFormValues): FamilyUpdateInput => ({ ...toFamilyBaseInput(v), id, headMemberId: toPositiveInt(v.headMemberId) })

/** A new bulk edit form: no family chosen and every field kept. */
export const emptyFamilyBulk = (): FamilyBulkFormValues => ({
  familyIds: [], homePhone: '', missionParishId: '', isActive: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '', copyPhysicalToMailing: false,
})

/** The body of a bulk update: the selected families and only the filled fields (an empty field keeps the stored value). */
export const toFamilyBulkInput = (v: FamilyBulkFormValues): FamilyBulkUpdateInput => ({
  familyIds: v.familyIds,
  homePhone: emptyToUndefined(v.homePhone),
  missionParishId: toPositiveInt(v.missionParishId),
  isActive: v.isActive === '' ? undefined : v.isActive === '1',
  mailingCity: emptyToUndefined(v.mailingCity),
  mailingStateId: toPositiveInt(v.mailingStateId),
  mailingZipCode: emptyToUndefined(v.mailingZipCode),
  mailingCountryId: toPositiveInt(v.mailingCountryId),
  copyPhysicalToMailing: v.copyPhysicalToMailing,
})

/** A new transfer dialog: nothing chosen. */
export const emptyFamilyTransfer = (): FamilyTransferFormValues => ({ toParishId: '', toMissionParishId: '', pastorFeedback: '' })

/** The body of a transfer: the family of the row and the dialog values (a blank mission parish is left out). */
export const toFamilyTransferInput = (familyId: number, v: FamilyTransferFormValues): FamilyTransferInput => ({
  familyId,
  toParishId: toPositiveInt(v.toParishId) ?? 0,
  toMissionParishId: toPositiveInt(v.toMissionParishId),
  pastorFeedback: v.pastorFeedback.trim(),
})

/** The Base Community choices: the active communities of the parish, plus the family's own when it has become inactive (it may keep it, decision P20). */
export const baseCommunityOptions = (active: LookupOption[], family?: Family): { value: string; label: string }[] => {
  const choices = active.map((item) => ({ value: idToText(item.id), label: item.name }))
  const ownId = idToText(family?.baseCommunityId)
  if (ownId === '' || choices.some((choice) => choice.value === ownId)) return choices
  return [{ value: ownId, label: family?.baseCommunityName ?? ownId }, ...choices]
}
