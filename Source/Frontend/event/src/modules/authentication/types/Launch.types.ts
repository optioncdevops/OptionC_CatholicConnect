import type { LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { CfrSession } from '@app/utilities/cfrSession'

/** The answer of `Authentication/AuthenticateLaunch` (`LaunchSignInResult`): a sign-in answer plus the values of the CFR App Switcher widget. */
export interface LaunchAnswer extends SignInAnswer {
  cfrUserId: string
  cfrEmail: string
  cfrLaunchToken: string
  cfrProductId: string
  /** The address of the other app (Donor) when the person signed in to that one last; no session is issued then. */
  redirectUrl: string | null
}

/** What the app keeps after a CFR launch: the signed-in session and the widget values. */
export interface LaunchResult {
  login: LoginResult
  cfr: CfrSession
  /** Where to go instead of staying in this app, or null to stay. */
  redirectUrl: string | null
}

/**
 * What the launch page sends: the one-time code CFR put in the launch address, or the hand-over token the other app (Event or Donor) sent the person here with
 * when they signed in to this app last. Exactly one of the two.
 */
export type LaunchCredential = { code: string } | { transfer: string }
