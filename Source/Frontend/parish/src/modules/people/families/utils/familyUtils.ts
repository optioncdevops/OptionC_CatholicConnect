import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Family, FamilyAddressValues, FamilyBulkFormValues, FamilyBulkUpdateInput, FamilyFormValues, FamilyInput, FamilyMemberFormValues, FamilyMemberInput, FamilyQuery,
  FamilyHousehold, FamilySetting, FamilyTransferFormValues, FamilyTransferInput, FamilyUpdateInput, TransferDestination,
  FamilyHeadChangeFormValues, FamilyHeadChangeInput, FamilyHeadChangeSource, FamilyHeadIssueQuery, FamilyHeadIssueType,
} from '../types/Family.types'

/** The issues of the Head Of Family Report, in the order of their numbers (the filter options and the issue column). */
export const FAMILY_HEAD_ISSUES: readonly { value: FamilyHeadIssueType; label: string }[] = Object.freeze([
  { value: 1, label: 'No Head' },
  { value: 2, label: 'Head Not In Family' },
  { value: 3, label: 'Head Archived Or Inactive' },
  { value: 4, label: 'Relationship Not Eligible' },
  { value: 5, label: 'Head Under 18' },
])

/** The label of an issue of the Head Of Family Report. */
export const familyHeadIssueLabel = (issue: FamilyHeadIssueType): string => FAMILY_HEAD_ISSUES.find((item) => item.value === issue)?.label ?? '-'

/** The issue filter of the report from the select text: '' is every issue. */
export const toFamilyHeadIssueType = (value: string): FamilyHeadIssueType | undefined => FAMILY_HEAD_ISSUES.find((item) => idToText(item.value) === value)?.value

/** The query of the Head Of Family Report from the table state and the issue filter. */
export const toFamilyHeadIssueQuery = (state: TableState, issueType: FamilyHeadIssueType | undefined): FamilyHeadIssueQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  issueType,
})

/** Where a head change came from, as the history shows it. */
export const familyHeadSourceLabel = (source: FamilyHeadChangeSource): string => (source === 1 ? 'Change Head Of Family' : 'Family Or Member Save')

/** A new Change Head Of Family dialog: no member chosen, effective today, no reason. */
export const emptyFamilyHeadChange = (today: string): FamilyHeadChangeFormValues => ({ memberId: '', effectiveOn: today, reason: '' })

/** The body of a head change: the family and the dialog values. */
export const toFamilyHeadChangeInput = (familyId: number, v: FamilyHeadChangeFormValues): FamilyHeadChangeInput => ({
  familyId,
  memberId: toPositiveInt(v.memberId) ?? 0,
  effectiveOn: v.effectiveOn,
  reason: v.reason.trim(),
})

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

/** A new family form: nothing typed, the country and state of the parish chosen (the legacy showed the parish's), the mailing address the physical one, active, a household of its own. */
export const emptyFamily = (setting?: FamilySetting): FamilyFormValues => ({
  code: '', name: '', homePhone: '', email: '',
  addressLine1: '', addressLine2: '', city: '', countryId: idToText(setting?.parishCountryId), stateId: idToText(setting?.parishStateId), zipCode: '',
  isMailingSameAsPhysical: true, mailingAddressLine1: '', mailingAddressLine2: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '',
  isActive: true, createAsHousehold: true, householdId: '',
})

/** Fills the edit form from the API row: a missing text is an empty field, the ids become text for the selects (the household fields belong to an add only). */
export const toFamilyFormValues = (family: Family): FamilyFormValues => ({
  code: family.code,
  name: family.name,
  homePhone: formatUsPhone(family.homePhone),
  email: family.email,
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
  createAsHousehold: false,
  householdId: '',
})

/** The family fields both calls send: the trimmed texts, the ids as numbers (a blank select is left out), the mailing fields only when they differ. */
const toFamilyBaseInput = (v: FamilyFormValues) => ({
  name: v.name.trim(),
  homePhone: v.homePhone.trim(),
  email: v.email.trim(),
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
  bloodGroupId: toPositiveInt(v.bloodGroupId),
  maritalStatus: toPositiveInt(v.maritalStatus),
  isHead: v.isHead,
  hasPortalAccess: v.hasPortalAccess,
  loginEmail: v.hasPortalAccess ? emptyToUndefined(v.loginEmail) : undefined,
  password: v.hasPortalAccess ? emptyToUndefined(v.password) : undefined,
})

/**
 * The body of an add: the family fields, the typed code (left out when blank; the API generates one when the parish does), the members of the dialog and
 * the household: a household of its own, or the chosen one.
 */
export const toFamilyInput = (v: FamilyFormValues, members: FamilyMemberFormValues[]): FamilyInput => ({
  ...toFamilyBaseInput(v),
  code: emptyToUndefined(v.code),
  members: members.map(toFamilyMemberInput),
  createAsHousehold: v.createAsHousehold,
  householdId: v.createAsHousehold ? undefined : toPositiveInt(v.householdId),
})

/** The physical address of a chosen household as family form values (Add Family: choosing a household fills the new family's address). */
export const householdAddressValues = (household: FamilyHousehold): FamilyAddressValues => ({
  addressLine1: household.addressLine1,
  addressLine2: household.addressLine2 ?? '',
  city: household.city,
  countryId: idToText(household.countryId),
  stateId: idToText(household.stateId),
  zipCode: formatUsZip(household.zipCode),
})

/** The label of a household in the picker of the Add Family form: the name with the code. */
export const familyHouseholdLabel = (household: FamilyHousehold): string => `${household.name} (${household.code})`

/** The body of an update: the family fields plus the id (the code never changes; the head is changed in the Change Head Of Family dialog). */
export const toFamilyUpdateInput = (id: number, v: FamilyFormValues): FamilyUpdateInput => ({ ...toFamilyBaseInput(v), id })

/** A new bulk edit form: no family chosen and every field kept. */
export const emptyFamilyBulk = (): FamilyBulkFormValues => ({
  familyIds: [], homePhone: '', isActive: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '', copyPhysicalToMailing: false,
})

/** The body of a bulk update: the selected families and only the filled fields (an empty field keeps the stored value). */
export const toFamilyBulkInput = (v: FamilyBulkFormValues): FamilyBulkUpdateInput => ({
  familyIds: v.familyIds,
  homePhone: emptyToUndefined(v.homePhone),
  isActive: v.isActive === '' ? undefined : v.isActive === '1',
  mailingCity: emptyToUndefined(v.mailingCity),
  mailingStateId: toPositiveInt(v.mailingStateId),
  mailingZipCode: emptyToUndefined(v.mailingZipCode),
  mailingCountryId: toPositiveInt(v.mailingCountryId),
  copyPhysicalToMailing: v.copyPhysicalToMailing,
})

/** A new transfer request dialog: nothing chosen. */
export const emptyFamilyTransfer = (): FamilyTransferFormValues => ({ toParishId: '', reason: '', proposedOn: '', remarks: '' })

/** The body of a transfer request: the family of the row and the dialog values (blank optional fields are left out). */
export const toFamilyTransferInput = (familyId: number, v: FamilyTransferFormValues): FamilyTransferInput => ({
  familyId,
  toParishId: toPositiveInt(v.toParishId) ?? 0,
  reason: v.reason.trim(),
  proposedOn: emptyToUndefined(v.proposedOn),
  remarks: emptyToUndefined(v.remarks.trim()),
})

/** The label of a destination in the picker of the Request Transfer dialog. */
export const transferDestinationLabel = (destination: TransferDestination): string =>
  destination.city ? `${destination.name}, ${destination.city} (${destination.dioceseName})` : `${destination.name} (${destination.dioceseName})`

/** The tabs of the Families page: the families, and the transfer requests (feature 307, since 2026-12-10 a tab instead of its own menu page). */
export type FamilyListTab = 'families' | 'transfers'

/** The tab the Families page opens with (`location.state`: `{ tab: 'transfers' }`, set by the `/family-transfers` route the notifications link to). */
export const familyListTabFrom = (state: unknown): FamilyListTab | undefined => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return undefined
  const { tab } = state
  return tab === 'families' || tab === 'transfers' ? tab : undefined
}
