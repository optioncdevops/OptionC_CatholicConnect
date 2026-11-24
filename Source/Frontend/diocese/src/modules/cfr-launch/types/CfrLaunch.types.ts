import type { LoginResult } from '@app/services/authService'
import type { SignInAnswer } from '@app/types/session'
import type { CfrSession } from '@app/utilities/cfrSession'

/** What the launch page sends to `Authentication/AuthenticateLaunch`: the one-time code CFR put in the launch address and, when CFR sent it, the kind of entity the person chose in the app hub. */
export interface CfrLaunchInput {
  code: string
  entityType?: string
}

/**
 * The answer of `Authentication/AuthenticateLaunch`: a sign-in answer plus the values of the CFR App Switcher widget. When the person belongs in the other app, no session is
 * issued and `redirectUrl` carries the address of that app (the session fields are then absent).
 */
export interface CfrLaunchAnswer extends Partial<SignInAnswer> {
  cfrUserId: string
  cfrEmail: string
  cfrLaunchToken: string
  cfrProductId: string
  redirectUrl?: string | null
}

/** A launch as the page uses it: the session (null when the person is sent to another app), the widget values to keep and where to go instead of staying. */
export interface CfrLaunchOutcome {
  session: LoginResult | null
  cfr: CfrSession
  redirectUrl: string | null
}
