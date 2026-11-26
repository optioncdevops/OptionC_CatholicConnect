/** An organisation open for sign-up (`Registration/GetOrganizations`: an active donor licence). */
export interface RegistrationOrganization {
  organizationId: number
  organizationName: string
}

/** What `Registration/CheckEmail` found: a new e-mail, an existing account (it signs up with its password), or already a member of the organisation. */
export type CheckEmailStatus = 'New' | 'Existing' | 'AlreadyMember'

/** The body of `Registration/CheckEmail`. */
export interface CheckEmailInput {
  email: string
  organizationId: number
}

/** The answer of `Registration/CheckEmail`. */
export interface CheckEmailAnswer {
  status: CheckEmailStatus
}

/** The body of `Registration/SignUp`; an existing account sends only its password (the names and phone stay empty and the API keeps the account's own). */
export interface SignUpInput {
  organizationId: number
  firstName: string
  lastName: string
  email: string
  /** The 10 digits of the phone number of a new account (legacy: required); empty for an existing account. */
  phoneNumber: string
  password: string
}

/** The checked e-mail and organisation the second step signs up with, and the API's answer to the check. */
export interface CheckedEmail {
  organizationId: number
  email: string
  status: CheckEmailStatus
  statusMessage: string
}

/** The values of the first step: the organisation (the select holds the id as text) and the e-mail. */
export interface CheckEmailFormValues {
  organizationId: string
  email: string
}

/** The values of the second step (an existing account fills in only the password). */
export interface SignUpFormValues {
  firstName: string
  lastName: string
  /** The digits only (the field shows the mask). */
  phoneNumber: string
  password: string
  confirmPassword: string
}
