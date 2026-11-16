import type { LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'

/** An organisation the signed-in Admin can work in (`Authentication/SignIn` and `SelectOrganization`, `organizations`). */
export interface DonorOrganization {
  organizationId: number
  organizationName: string
}

/** The answer of `Authentication/SignIn` and `SelectOrganization` of the Donor API: the session plus the organisation choice of an Admin. */
export interface DonorSignInAnswer extends SignInAnswer {
  organizations: DonorOrganization[] | null
  /** True when the user must choose an organisation (`SelectOrganization`) before the session is complete. */
  requiresOrganization: boolean
}

/** The body of `Authentication/SignIn`. */
export interface SignInInput {
  email: string
  password: string
}

/** A call of `Authentication/SelectOrganization`: the body is the organisation id; the token is the one the sign-in issued. */
export interface SelectOrganizationInput {
  token: string
  organizationId: number
}

/** A sign-in or organisation choice as the page uses it: the session to keep, and whether an organisation must still be chosen. */
export interface SignInOutcome {
  session: LoginResult
  organizations: DonorOrganization[]
  requiresOrganization: boolean
}

/** The values of the sign-in form. */
export interface SignInFormValues {
  email: string
  password: string
}

/** The values of the organisation chooser (the select holds the id as text). */
export interface SelectOrganizationFormValues {
  organizationId: string
}
