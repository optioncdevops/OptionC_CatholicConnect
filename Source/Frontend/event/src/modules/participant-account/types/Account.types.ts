import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The participant as the account calls answer it (no password ever). */
export interface ParticipantAccount {
  id: number
  email: string
  firstName: string
  lastName: string
  isEmailVerified: boolean
}

/** The profile of the signed-in participant (`ParticipantAccount/GetProfile`). */
export interface ParticipantProfile extends ParticipantAccount {
  middleName: string | null
  dateOfBirth: string | null
  gender: number | null
  phone: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number | null
  countryName: string | null
}

/** The answer of a sign-up or a sign-in: the participant token and the participant. */
export interface SignInAnswer {
  token: string
  expiresAt: string
  participant: ParticipantAccount
}

/** The body of `ParticipantAccount/SignIn`. */
export interface SignInInput {
  email: string
  password: string
}

/** The values of the sign-in form. */
export type SignInFormValues = SignInInput

/** The body of `ParticipantAccount/SignUp`; no parish and no role: a participant is one account per e-mail. */
export interface SignUpInput {
  email: string
  password: string
  confirmPassword: string
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string | null
  gender: number | null
  phone: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  /** The identifier of the captcha image the form was given (`ParticipantAccount/GetCaptcha`). */
  captchaId: string | null
  /** The characters the visitor typed for that image; the API checks them once. */
  captchaAnswer: string | null
}

/** The values of the sign-up form; the selects and the optional texts hold `''` when empty. */
export interface SignUpFormValues {
  email: string
  password: string
  confirmPassword: string
  firstName: string
  middleName: string
  lastName: string
  dateOfBirth: string
  gender: string
  phone: string
  addressLine1: string
  addressLine2: string
  city: string
  countryId: string
  stateId: string
  zipCode: string
  /** The characters the visitor typed for the captcha image; empty until typed. */
  captchaAnswer: string
}

/** A new image captcha (`ParticipantAccount/GetCaptcha`): the identifier to send back with the answer and the image as a data address. */
export interface CaptchaChallenge {
  captchaId: string
  image: string
}

/** The body of `ParticipantAccount/ChangePassword` and the values of its form. */
export interface ChangePasswordInput {
  currentPassword: string
  newPassword: string
  confirmPassword: string
}

/** The values of the change password form. */
export type ChangePasswordFormValues = ChangePasswordInput

/** The body of `ParticipantAccount/VerifyEmail` and the values of its form. */
export interface VerifyEmailInput {
  code: string
}

/** The values of the verify e-mail form. */
export type VerifyEmailFormValues = VerifyEmailInput

/** A country of the sign-up form (`PublicEvent/GetCountries`). */
export interface CountryRow {
  id: number
  name: string
  code: string
  hasStates: boolean
}

/** A state of the sign-up form (`PublicEvent/GetStates`). */
export interface StateRow {
  id: number
  countryId: number
  name: string
}

/** The query of the country list: the server search of the select. */
export type CountryQuery = PageQuery

/** The query of the state list: the country and the server search of the select. */
export interface StateQuery extends PageQuery {
  countryId: number
}

/** Where the sign-in and sign-up pages return to (set by the route guard or the checkout). */
export interface ReturnState {
  from?: string
  fromState?: unknown
}

/** One choice of a fixed list (gender): the value as text and its label. */
export interface AccountChoice {
  value: string
  label: string
}
