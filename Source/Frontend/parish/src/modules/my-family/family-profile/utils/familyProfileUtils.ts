import type { BadgeTone } from '@app/components/ui'
import { wholeYearsSince } from '@app/utilities/dateFormat'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FamilyMemberRequest, FamilyMemberRequestFormValues, FamilyMemberRequestInput, FamilyMemberRequestOptions, FamilyProfileFamily, FamilyProfileFormValues,
  FamilyProfileUpdateInput, FamilySacramentStatus, MyHouseholdSummary,
} from '../types/FamilyProfile.types'

/** The family address on one line: the address lines, the city, the state with the zip code, the country. */
export const familyProfileAddress = (family: FamilyProfileFamily): string =>
  joinFilled([family.addressLine1, family.addressLine2, family.city, joinFilled([family.stateName, family.zipCode], ' '), family.countryName])

/** The mailing address on one line, or "Same As Physical Address" when the family keeps one address. */
export const familyProfileMailingAddress = (family: FamilyProfileFamily): string =>
  family.isMailingSameAsPhysical
    ? 'Same As Physical Address'
    : joinFilled([family.mailingAddressLine1, family.mailingAddressLine2, family.mailingCity, joinFilled([family.mailingStateName, family.mailingZipCode], ' '), family.mailingCountryName])

/** The tone of a status badge: green when active, grey when inactive. */
export const familyProfileStatusTone = (isActive: boolean): BadgeTone => (isActive ? 'success' : 'neutral')

/** The four sacraments of the Family Sacramental Status grid, in the order of the columns. */
export const STATUS_SACRAMENTS: readonly { id: string; header: string; received: (row: FamilySacramentStatus) => boolean }[] = Object.freeze([
  { id: 'baptism', header: 'Baptism', received: (row: FamilySacramentStatus) => row.hasBaptism },
  { id: 'eucharist', header: 'Holy Eucharist', received: (row: FamilySacramentStatus) => row.hasEucharist },
  { id: 'confirmation', header: 'Confirmation', received: (row: FamilySacramentStatus) => row.hasConfirmation },
  { id: 'matrimony', header: 'Matrimony', received: (row: FamilySacramentStatus) => row.hasMatrimony },
])

/** The tone of a sacrament badge: green when received, grey when nothing is recorded. */
export const sacramentStatusTone = (received: boolean): BadgeTone => (received ? 'success' : 'neutral')

/** The text of a sacrament badge. */
export const sacramentStatusLabel = (received: boolean): string => (received ? 'Received' : 'Not Recorded')

/** Fills the Edit Family Info dialog from the stored family: a missing text is an empty field, the ids become text for the selects. */
export const toFamilyProfileFormValues = (family: FamilyProfileFamily): FamilyProfileFormValues => ({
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
})

/** The body of the update: the trimmed texts, the ids as numbers (a blank select is left out), the mailing fields only when they differ. */
export const toFamilyProfileUpdateInput = (v: FamilyProfileFormValues): FamilyProfileUpdateInput => ({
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
})

/** A whole number of years as text ("1 Year", "12 Years"), or undefined when there is no date to count from. */
export const yearsLabel = (value: string | null | undefined): string | undefined => {
  const years = wholeYearsSince(value)
  return years === undefined ? undefined : `${String(years)} ${years === 1 ? 'Year' : 'Years'}`
}

/** The member count of the Family Members card ("1 Member", "4 Members"). */
export const memberCountLabel = (count: number): string => `${String(count)} ${count === 1 ? 'Member' : 'Members'}`

/** The household address on one line: the address lines, the city, the state with the zip code, the country. */
export const myHouseholdAddress = (household: MyHouseholdSummary): string =>
  joinFilled([household.addressLine1, household.addressLine2, household.city, joinFilled([household.stateName, household.zipCode], ' '), household.countryName])

/** The Head of Household with the family ("Carter, Ann (Carter)"), or undefined when the household has no valid head. */
export const myHouseholdHead = (household: MyHouseholdSummary): string | undefined =>
  household.headName === null ? undefined : joinFilled([household.headName, household.headFamilyName ? `(${household.headFamilyName})` : null], ' ')

/** The family count of the Household card ("1 Family", "3 Families"). */
export const familyCountLabel = (count: number): string => `${String(count)} ${count === 1 ? 'Family' : 'Families'}`

/** The gender values of the API: 0 male, 1 female. */
export const GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The Hispanic values: empty means not stated. */
export const HISPANIC_OPTIONS = [{ value: '1', label: 'Yes' }, { value: '0', label: 'No' }]

/** The marital status values of the API: 1 Single, 2 Married. */
export const MARITAL_OPTIONS = [{ value: '1', label: 'Single' }, { value: '2', label: 'Married' }]

/** The states of a family member request, with the tone of the status badge. */
const MEMBER_REQUEST_STATUSES: readonly { value: number; label: string; tone: BadgeTone }[] = [
  { value: 1, label: 'Waiting', tone: 'warning' },
  { value: 2, label: 'Approved', tone: 'success' },
  { value: 3, label: 'Rejected', tone: 'danger' },
]

/** The text and the badge tone of a family member request status. */
export const memberRequestStatus = (status: number): { label: string; tone: BadgeTone } =>
  MEMBER_REQUEST_STATUSES.find((item) => item.value === status) ?? { label: '', tone: 'neutral' }

/** The full name of the person of a request ("First Middle Last"). */
export const memberRequestName = (request: FamilyMemberRequest): string => joinFilled([request.firstName, request.middleName, request.lastName], ' ')

/** The select options of the Add Family Member dialog from its lists. */
export const familyMemberRequestOptions = (options: FamilyMemberRequestOptions) => ({
  prefixes: options.prefixes.map((item) => ({ value: idToText(item.id), label: item.name })),
  ethnicities: options.ethnicities.map((item) => ({ value: idToText(item.id), label: item.name })),
  relationships: options.relationshipTypes.map((item) => ({ value: idToText(item.id), label: item.name })),
  bloodGroups: options.bloodGroups.map((item) => ({ value: idToText(item.id), label: item.code })),
})

/** A new Add Family Member form: nothing typed. */
export const emptyFamilyMemberRequest = (): FamilyMemberRequestFormValues => ({
  prefixId: '', firstName: '', middleName: '', lastName: '', dateOfBirth: '', gender: '', isHispanic: '', ethnicityId: '', relationshipTypeId: '', email: '', mobile: '',
  bloodGroupId: '', maritalStatus: '',
})

/** The body of a family member request from the form values: the trimmed texts, the selects as numbers. */
export const toFamilyMemberRequestInput = (v: FamilyMemberRequestFormValues): FamilyMemberRequestInput => ({
  prefixId: toPositiveInt(v.prefixId),
  firstName: v.firstName.trim(),
  middleName: emptyToUndefined(v.middleName),
  lastName: v.lastName.trim(),
  dateOfBirth: v.dateOfBirth,
  gender: v.gender === '1' ? 1 : 0,
  isHispanic: v.isHispanic === '' ? undefined : v.isHispanic === '1',
  ethnicityId: toPositiveInt(v.ethnicityId) ?? 0,
  relationshipTypeId: toPositiveInt(v.relationshipTypeId) ?? 0,
  email: emptyToUndefined(v.email),
  mobile: v.mobile.trim(),
  bloodGroupId: toPositiveInt(v.bloodGroupId),
  maritalStatus: toPositiveInt(v.maritalStatus),
})
