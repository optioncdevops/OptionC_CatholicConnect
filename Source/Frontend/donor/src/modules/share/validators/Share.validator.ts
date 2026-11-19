/**
 * True when the address carries a token to check. Whether it is a valid share link is decided by the API only (`EventShare/Resolve` and
 * `Accept` answer one generic message for any token that is unknown, malformed or no longer valid).
 */
export const hasShareToken = (token: string | undefined): token is string => token !== undefined && token.trim().length > 0
