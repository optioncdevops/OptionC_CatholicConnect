/** The pages of the public participant portal (`event-acutis`) that an event link can name; the same paths exist in the portal. */
export const PORTAL_LINK_PATHS = Object.freeze(['registration', 'sharing'] as const)

/**
 * The address a public event link forwards to: the portal origin, the path of the link and its query string (`?eventId=12`).
 * `''` when no portal address is configured, so the page can say so instead of leaving.
 */
export const toPortalAddress = (portalUrl: string, pathname: string, search: string): string => (portalUrl === '' ? '' : `${portalUrl}${pathname}${search}`)
