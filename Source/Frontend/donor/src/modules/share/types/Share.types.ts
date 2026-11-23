/** The answer of `EventShare/Resolve`: only the names, nothing else before sign-in. */
export interface ShareLinkSummary {
  eventName: string
  organizationName: string
}

/** The answer of `EventShare/Accept`: the event to open, and whether the caller joined its organisation or was referred now. */
export interface ShareAccepted {
  eventId: number
  isJoined: boolean
  isReferred: boolean
}

/** The body of `EventShare/Resolve` and `EventShare/Accept` (in the body, so the token never sits in an API address or a log). */
export interface ShareTokenInput {
  token: string
}

/** What the sign-in and sign-up pages receive in `location.state`: the share page to come back to. */
export interface ShareReturnState {
  from: string
}
