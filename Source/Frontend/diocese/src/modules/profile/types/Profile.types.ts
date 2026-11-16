/**
 * The profile of the signed-in user (`Profile/GetProfile`): the account (read only on the page), the contact details (null fields until the user saves
 * them; `mailingSameAsAddress` is true until then) with the state and country names, and whether a photo is stored. The address is the main
 * (physical) address of the person; the mailing address is used only when it differs.
 */
export interface Profile {
  userId: number
  firstName: string
  lastName: string | null
  email: string
  roleName: string
  dioceseName: string | null
  mobile: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number | null
  countryName: string | null
  mailingSameAsAddress: boolean
  mailingAddressLine1: string | null
  mailingAddressLine2: string | null
  mailingCity: string | null
  mailingStateId: number | null
  mailingStateName: string | null
  mailingZipCode: string | null
  mailingCountryId: number | null
  mailingCountryName: string | null
  hasPhoto: boolean
}

/** A country of the Contact Details dialog (`Profile/GetProfileOptions`); `hasStates` says a state is required. */
export interface ProfileCountryOption {
  countryId: number
  countryName: string
  hasStates: boolean
}

/** A state of the Contact Details dialog with its country (`Profile/GetProfileOptions`). */
export interface ProfileStateOption {
  stateId: number
  countryId: number
  stateName: string
}

/** The answer of `Profile/GetProfileOptions`: the countries and the states in one call. */
export interface ProfileOptions {
  countries: ProfileCountryOption[]
  states: ProfileStateOption[]
}

/**
 * The body of `Profile/UpdateContact`: the mobile number, the address and, unless the mailing address is the same, the mailing address (the mailing
 * fields are ignored by the API when `mailingSameAsAddress` is true). The API knows the user.
 */
export interface ContactInput {
  mobile: string
  addressLine1: string
  addressLine2?: string
  city: string
  stateId?: number
  zipCode: string
  countryId: number
  mailingSameAsAddress: boolean
  mailingAddressLine1?: string
  mailingAddressLine2?: string
  mailingCity?: string
  mailingStateId?: number
  mailingZipCode?: string
  mailingCountryId?: number
}

/** The values of the Contact Details dialog: every text as text, the selects as the id text (empty when none), the switch as a boolean. */
export interface ContactFormValues {
  mobile: string
  addressLine1: string
  addressLine2: string
  city: string
  stateId: string
  zipCode: string
  countryId: string
  mailingSameAsAddress: boolean
  mailingAddressLine1: string
  mailingAddressLine2: string
  mailingCity: string
  mailingStateId: string
  mailingZipCode: string
  mailingCountryId: string
}

/** The change password form (`Authentication/ChangePassword`). */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form: the same three texts the API receives. */
export type ChangePasswordFormValues = ChangePasswordInput
