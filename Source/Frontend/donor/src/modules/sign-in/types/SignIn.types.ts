import type { LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { CfrSession } from '@app/utilities/cfrSession'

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

/** The answer of `Authentication/AuthenticateLaunch` of the Donor API: a sign-in answer plus the values of the CFR App Switcher widget. */
export interface DonorLaunchAnswer extends DonorSignInAnswer {
  cfrUserId: string
  cfrEmail: string
  cfrLaunchToken: string
  cfrProductId: string
  /** The address of the other app (Event) when the person signed in to that one last; no session is issued then. */
  redirectUrl: string | null
}

/** A launch from the CFR app hub as the page uses it: the sign-in outcome (an organisation may still have to be chosen) and the widget values to keep once the session is complete. */
export interface LaunchOutcome {
  outcome: SignInOutcome
  cfr: CfrSession
  /** Where to go instead of staying in this app, or null to stay. */
  redirectUrl: string | null
}

/**
 * What the launch page sends: the one-time code CFR put in the launch address, or the hand-over token the other app (Event or Donor) sent the person here with
 * when they signed in to this app last. Exactly one of the two.
 */
export type LaunchCredential = { code: string } | { transfer: string }
