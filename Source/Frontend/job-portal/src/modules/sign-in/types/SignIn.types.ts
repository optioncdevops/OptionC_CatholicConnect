import type { MenuEntry, SessionUser } from '@app/types/session'
import type { CfrSession } from '@app/utilities/cfrSession'

/** The role of an account in the Job Portal: 1 Job Seeker, 2 Diocese Poster, 3 Parish Poster, 4 Organization Poster. */
export type PortalRole = 1 | 2 | 3 | 4

/** Where the account comes from in Catholic Connect: 1 parish user, 2 parishioner, 3 organization user. */
export type SourceKind = 1 | 2 | 3

/** One Job Portal account of the signed-in person (`AccountResult` of the Job Portal API). The ids and the role come from the API, never from the browser. */
export interface AccountResult {
  accountId: number
  email: string
  firstName: string
  lastName: string
  sourceKind: SourceKind
  sourceRoleId: number | null
  portalRole: PortalRole
  dioceseId: number | null
  dioceseName: string | null
  vicariateId: number | null
  vicariateName: string | null
  parishId: number | null
  parishName: string | null
  organizationId: number | null
  organizationName: string | null
  isAdult: boolean
}

/** What the launch page sends to `Authentication/AuthenticateLaunch`: the one-time code CFR put in the launch address. */
export interface LaunchSignInInput {
  code: string
}

/** The answer of `Authentication/ChooseAccount`: a new token for the chosen account. */
export interface AccountTokenAnswer {
  token: string
  expiresAt: string
  account: AccountResult
}

/** The answer of `Authentication/AuthenticateLaunch` (`LaunchSignInResult`): the session of the first account, every account of the person and the values of the CFR App Switcher widget. */
export interface LaunchSignInAnswer extends AccountTokenAnswer {
  accounts: AccountResult[]
  /** True when the person has more than one account and chooses the one to work with. */
  requiresChoice: boolean
  cfrUserId: string
  cfrEmail: string
  cfrLaunchToken: string
  cfrProductId: string
}

/** What the input of `Authentication/ChooseAccount` holds. */
export interface ChooseAccountInput {
  accountId: number
}

/** A session as the app keeps it: the token, the user and the menu of the account's portal role (the shared session store). */
export interface AccountSession {
  token: string
  user: SessionUser
  menu: MenuEntry[]
}

/** A launch as the page uses it: the session to keep, whether the person still chooses an account and the widget values to keep. */
export interface LaunchOutcome {
  session: AccountSession
  requiresChoice: boolean
  cfr: CfrSession
}

/** What the sign-in page sends to `Authentication/SignIn` (JP0b): the e-mail and the password of the parish site. Never stored, logged or put in a URL. */
export interface PasswordSignInInput {
  email: string
  password: string
}

/** The answer of `Authentication/SignIn`: the launch answer without the CFR widget values (the session of the first account and whether the person chooses one). */
export interface PasswordSignInAnswer extends AccountTokenAnswer {
  /** True when the person has more than one account and chooses the one to work with. */
  requiresChoice: boolean
}

/** A password sign-in as the page uses it: the session to keep and whether the person still chooses an account. */
export interface PasswordSignInOutcome {
  session: AccountSession
  requiresChoice: boolean
}

/** The values of the sign-in form. */
export interface SignInFormValues {
  email: string
  password: string
}

/** What the Forgot Password page sends to `Authentication/ForgotPassword`. */
export interface ForgotPasswordInput {
  email: string
}

/** The values of the Forgot Password form. */
export interface ForgotPasswordFormValues {
  email: string
}

/** What the Reset Password page sends to `Authentication/ResetPassword`: the one-time token of the mail link and the new password. */
export interface ResetPasswordInput {
  token: string
  newPassword: string
}

/** The values of the Reset Password form (the confirmation stays in the form). */
export interface ResetPasswordFormValues {
  newPassword: string
  confirmPassword: string
}

/** What the launch page hands to the No Access page: the API's message, shown unchanged. */
export interface NoAccessState {
  message: string
}

/** One place of an account as the page shows it (Diocese, Deanery, Parish, Organization). */
export interface AccountPlace {
  key: string
  label: string
  value: string
}
