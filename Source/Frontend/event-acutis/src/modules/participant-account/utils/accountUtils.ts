import type { Option } from '@app/components/form'
import type { SessionUser } from '@app/types/session'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { AccountChoice, CountryQuery, CountryRow, ParticipantAccount, ReturnState, SignUpFormValues, SignUpInput, StateQuery, StateRow } from '../types/Account.types'
import { ACCOUNT_GENDERS } from '../validators/Account.validator'

/** The page size of the server search of the Country and State selects (the backend maximum). */
export const PLACE_PAGE_SIZE = 100

/** The genders, in the order shown. */
export const GENDERS: readonly AccountChoice[] = [
  { value: ACCOUNT_GENDERS.male, label: 'Male' },
  { value: ACCOUNT_GENDERS.female, label: 'Female' },
  { value: ACCOUNT_GENDERS.other, label: 'Other' },
]

/** The session user of a participant of a sign-in or sign-up answer. */
export const toSessionUser = (participant: ParticipantAccount): SessionUser => ({
  id: idToText(participant.id),
  name: `${participant.firstName} ${participant.lastName}`.trim(),
  email: participant.email,
  emailVerified: participant.isEmailVerified,
})

/** Where to go after signing in: the page the guard or the checkout named, else My Events. */
export const toReturnState = (state: unknown): ReturnState => {
  const value = state as ReturnState | null | undefined
  return { from: typeof value?.from === 'string' ? value.from : undefined, fromState: value?.fromState }
}

/** A new sign-up form. */
export const emptySignUp = (): SignUpFormValues => ({
  email: '', password: '', confirmPassword: '', firstName: '', middleName: '', lastName: '', dateOfBirth: '', gender: '',
  phone: '', addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '', captchaAnswer: '',
})

/** The body of the sign-up: blanks become `null`, the selects become numbers; the captcha identifier is the one of the image on screen. */
export const toSignUpInput = (values: SignUpFormValues, captchaId: string): SignUpInput => ({
  email: values.email.trim(),
  password: values.password,
  confirmPassword: values.confirmPassword,
  firstName: values.firstName.trim(),
  middleName: emptyToUndefined(values.middleName) ?? null,
  lastName: values.lastName.trim(),
  dateOfBirth: emptyToUndefined(values.dateOfBirth) ?? null,
  gender: toPositiveInt(values.gender) ?? null,
  phone: emptyToUndefined(values.phone) ?? null,
  addressLine1: emptyToUndefined(values.addressLine1) ?? null,
  addressLine2: emptyToUndefined(values.addressLine2) ?? null,
  city: emptyToUndefined(values.city) ?? null,
  stateId: toPositiveInt(values.stateId) ?? null,
  zipCode: emptyToUndefined(values.zipCode) ?? null,
  countryId: toPositiveInt(values.countryId) ?? null,
  captchaId: emptyToUndefined(captchaId) ?? null,
  captchaAnswer: emptyToUndefined(values.captchaAnswer) ?? null,
})

/** The query of the Country select: the typed text, the first page, by name. */
export const toCountryQuery = (search: string): CountryQuery => ({ pageNumber: 1, pageSize: PLACE_PAGE_SIZE, search: emptyToUndefined(search), sortBy: 'name', sortDescending: false })

/** The query of the State select of a country. */
export const toStateQuery = (countryId: string, search: string): StateQuery => ({
  countryId: toPositiveInt(countryId) ?? 0, pageNumber: 1, pageSize: PLACE_PAGE_SIZE, search: emptyToUndefined(search), sortBy: 'name', sortDescending: false,
})

/** The countries as select options (the id as text). */
export const toCountryOptions = (rows: readonly CountryRow[] | undefined): Option[] => (rows ?? []).map((row) => ({ value: idToText(row.id), label: row.name }))

/** The states as select options (the id as text). */
export const toStateOptions = (rows: readonly StateRow[] | undefined): Option[] => (rows ?? []).map((row) => ({ value: idToText(row.id), label: row.name }))

/** The genders as select options. */
export const toGenderOptions = (): Option[] => GENDERS.map((choice) => ({ value: choice.value, label: choice.label }))
