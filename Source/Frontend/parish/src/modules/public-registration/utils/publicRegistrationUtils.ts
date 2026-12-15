import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FamilyRegistrationFormValues, FamilyRegistrationInput, MemberRegistrationInput, PersonFormValues, RegistrationForm, RegistrationKind, RegistrationParish, RegistrationPersonInput,
} from '../types/PublicRegistration.types'

/** The gender values of the API: 0 male, 1 female. */
export const GENDER_OPTIONS = [{ value: '0', label: 'Male' }, { value: '1', label: 'Female' }]

/** The Hispanic values: empty means not stated. */
export const HISPANIC_OPTIONS = [{ value: '1', label: 'Yes' }, { value: '0', label: 'No' }]

/** The marital status values of the API: 1 Single, 2 Married. */
export const MARITAL_OPTIONS = [{ value: '1', label: 'Single' }, { value: '2', label: 'Married' }]

/** The pages of the online registration: the choice between the two registrations, then one form page per registration (all with `?key=`). */
export const REGISTRATION_PATHS = { choice: '/register', family: '/register-family', member: '/register-member' } as const

/** The title of each registration's form page (also the title of its toasts). */
export const REGISTRATION_TITLES: Record<RegistrationKind, string> = { family: 'Family Registration', member: 'Member Registration' }

/** The registration of a form page from its path. */
export const registrationKindOf = (pathname: string): RegistrationKind => (pathname.startsWith(REGISTRATION_PATHS.member) ? 'member' : 'family')

/** A page of the online registration with the key of the parish's link. */
export const registrationUrl = (path: string, key: string): string => `${path}?key=${encodeURIComponent(key)}`

/** The address of the parish card on one line. */
export const parishAddress = (parish: RegistrationParish): string =>
  joinFilled([parish.addressLine1, parish.addressLine2, parish.city, parish.stateName, parish.zipCode, parish.countryName])

/** The select options of the person form from the lists of the page (the study levels, programs and occupations are the member registration's, P62). */
export const personOptions = (form: RegistrationForm) => ({
  prefixes: form.prefixes.map((item) => ({ value: idToText(item.id), label: item.name })),
  ethnicities: form.ethnicities.map((item) => ({ value: idToText(item.id), label: item.name })),
  relationships: form.relationshipTypes.map((item) => ({ value: idToText(item.id), label: item.name })),
  bloodGroups: form.bloodGroups.map((item) => ({ value: idToText(item.id), label: item.code })),
  studyLevels: form.studyLevels.map((item) => ({ value: idToText(item.id), label: item.name })),
  programs: form.programs.map((item) => ({ value: idToText(item.id), label: item.name, studyLevelId: idToText(item.studyLevelId) })),
  occupations: form.occupations.map((item) => ({ value: idToText(item.id), label: item.name })),
})

/** A new person form: nothing typed, not the head; for a member registration the country and state of the parish are chosen (`parish` given). */
export const emptyPerson = (parish?: RegistrationParish): PersonFormValues => ({
  prefixId: '', firstName: '', middleName: '', lastName: '', dateOfBirth: '', gender: '', isHispanic: '', ethnicityId: '', relationshipTypeId: '', email: '', mobile: '',
  bloodGroupId: '', maritalStatus: '', isHead: false, addressLine1: '', addressLine2: '', city: '', countryId: idToText(parish?.parishCountryId),
  stateId: idToText(parish?.parishStateId), zipCode: '', studyLevelId: '', programId: '', occupationId: '', annualIncome: undefined,
})

/** A new family form: nothing typed, the country and state of the parish chosen, the mailing address the physical one. */
export const emptyFamilyRegistration = (parish?: RegistrationParish): FamilyRegistrationFormValues => ({
  name: '', homePhone: '', email: '', addressLine1: '', addressLine2: '', city: '', countryId: idToText(parish?.parishCountryId), stateId: idToText(parish?.parishStateId),
  zipCode: '', isMailingSameAsPhysical: true, mailingAddressLine1: '', mailingAddressLine2: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '',
})

/** One person of the body from the form values: the trimmed texts, the selects as numbers. */
export const toPersonInput = (v: PersonFormValues): RegistrationPersonInput => ({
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
  isHead: v.isHead,
})

/** The body of a family registration: the key, the family fields (the mailing fields only when they differ) and the people. */
export const toFamilyRegistrationInput = (key: string, v: FamilyRegistrationFormValues, people: PersonFormValues[]): FamilyRegistrationInput => ({
  key,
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
  members: people.map(toPersonInput),
})

/** The body of a member registration: the key, the person (never the head), the member's own address and the profile fields (P62). */
export const toMemberRegistrationInput = (key: string, v: PersonFormValues): MemberRegistrationInput => ({
  ...toPersonInput(v),
  isHead: false,
  key,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? 0,
  studyLevelId: toPositiveInt(v.studyLevelId),
  programId: toPositiveInt(v.programId),
  occupationId: toPositiveInt(v.occupationId),
  annualIncome: v.annualIncome,
})
