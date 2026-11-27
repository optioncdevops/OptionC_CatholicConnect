import type { ShareReturnState, ShareTokenInput } from '../types/Share.types'

/** The pages the share landing leads to. */
export const SHARE_PATHS = Object.freeze({
  signIn: '/login',
  signUp: '/sign-up',
  /** The event details (`{ eventId }` in `location.state`). */
  eventDetails: '/event-details',
} as const)

/** The body of Resolve and Accept. */
export const toTokenInput = (token: string): ShareTokenInput => ({ token })

/** The state that brings the visitor back to this share page after the sign-in (or the sign-up and then the sign-in). */
export const returnStateOf = (pathname: string): ShareReturnState => ({ from: pathname })
