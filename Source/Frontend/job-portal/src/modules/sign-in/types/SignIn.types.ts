import type { MenuEntry, SessionUser } from '@app/types/session'
import type { CfrSession } from '@app/utilities/cfrSession'

/** The role of an account in the Job Portal: 1 Job Seeker, 2 Diocese Poster, 3 Parish Poster, 4 School Poster. */
export type PortalRole = 1 | 2 | 3 | 4

/** The kind of CFR place of an account: 1 diocese, 2 parish, 3 school (JP11). */
export type UnitKind = 1 | 2 | 3

/**
 * One Job Portal account of the signed-in person (`AccountResult` of the Job Portal API): one per CFR place (a diocese, a parish or a school, JP11). The ids
 * and the role come from the API, never from the browser.
 */
export interface AccountResult {
  accountId: number
  cfrUserId: string
  email: string
  firstName: string
  lastName: string
  productId: string
  sourceRoleId: number | null
  unitKind: UnitKind
  unitId: number
  portalRole: PortalRole
  dioceseId: number | null
  dioceseName: string | null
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

/** What the launch page hands to the No Access page: the API's message, shown unchanged. */
export interface NoAccessState {
  message: string
}

/** One place of an account as the page shows it (Diocese, Parish, School). */
export interface AccountPlace {
  key: string
  label: string
  value: string
}
