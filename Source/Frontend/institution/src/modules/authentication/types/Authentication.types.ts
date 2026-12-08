import type { LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { CfrSession } from '@app/utilities/cfrSession'

/** The values of the sign-in form (the body of `Authentication/SignIn`). */
export interface SignInFormValues {
  email: string
  password: string
}

/** The body of `Authentication/SignIn`. */
export type SignInInput = SignInFormValues

/** One institution the account may open (`institutions[]` of the sign-in answer): portal role 1 Institution Admin, 2 Staff. */
export interface InstitutionOption {
  institutionId: number
  institutionName: string
  institutionTypeName: string
  city: string | null
  dioceseName: string
  portalRole: number
  roleName: string
}

/**
 * The answer of `Authentication/SignIn` and `SelectInstitution` (`SignInResult`): the shared sign-in answer plus the institution choice. When
 * `requiresInstitutionChoice` is true the token is a choice token (it opens only `GetInstitutions` and `SelectInstitution`) and the menu is empty.
 */
export interface InstitutionSignInAnswer extends SignInAnswer {
  requiresInstitutionChoice: boolean
  institutions: InstitutionOption[]
}

/** The answer of `Authentication/AuthenticateLaunch`: a sign-in answer plus the values of the CFR App Switcher widget. */
export interface InstitutionLaunchAnswer extends InstitutionSignInAnswer, CfrSession {}

/** An account with more than one institution: the choice token and the institutions to choose from (Choose Your Institution, IN19). */
export interface InstitutionChoice {
  token: string
  institutions: InstitutionOption[]
}

/** A sign-in as the pages use it: the session when one institution opened, or the choice when the person must choose first. */
export interface SignInOutcome {
  session: LoginResult | null
  choice: InstitutionChoice | null
}

/** A CFR launch as the page uses it: the sign-in outcome and the widget values to keep. */
export interface LaunchOutcome extends SignInOutcome {
  cfr: CfrSession
}

/** What the CFR launch page sends to `Authentication/AuthenticateLaunch`: the one-time code and, when CFR sent them, the entity kind and the institution id. */
export interface CfrLaunchInput {
  code: string
  entityType?: string
  entityId?: number
}

/** The body of `Authentication/SelectInstitution`. */
export interface SelectInstitutionInput {
  institutionId: number
}

/** The `location.state` of Choose Your Institution: the choice, the page to open afterwards and, after a CFR launch, the widget values. */
export interface ChooseInstitutionState {
  choice: InstitutionChoice
  from?: string
  cfr?: CfrSession
}

/** The body of `Authentication/ForgotPassword`: the e-mail of the account (the answer never says whether it exists). */
export interface ForgotPasswordInput {
  email: string
}

/** The body of `Authentication/SetPassword`: the one-time token of the mail link and the new password typed twice. */
export interface SetPasswordInput {
  token: string
  newPassword: string
  confirmPassword: string
}

/** The values of the forgot password form. */
export interface ForgotPasswordFormValues {
  email: string
}

/** The values of the set password form (the token is not a form field: it comes from the link). */
export interface SetPasswordFormValues {
  newPassword: string
  confirmPassword: string
}
