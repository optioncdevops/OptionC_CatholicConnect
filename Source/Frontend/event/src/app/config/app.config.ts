import type { NavLayout } from '@app/components/layout/navTree'
import type { AccountPhotoSource } from '@app/hooks/useAccountPhoto'
import type { PagePreviewResolver } from '@app/components/layout/PageHeader'
import { idToText, queryParam, toPositiveInt } from '@app/utilities/valueConvert'
import type { ApiService } from './apiRoutes'
import { env } from './env'

/** The API that issues the sign-in token of this app: the Event API (Authentication/SignIn, decision EV2 of Doc/Migration/Event/README.md). */
const authApi: ApiService | null = 'event'

/** The route of the signed-in user's own profile page, or null when the app has none (the account menu then has no Profile entry). */
const profilePath: string | null = '/profile'

/** Where the API serves the signed-in user's own photo (the header avatar), or null when the app serves none (the avatar shows the initials). */
const accountPhoto: AccountPhotoSource | null = null

/** Where the menu shows on a large screen: 'top' = a bar of section dropdowns under the top bar, 'side' = the left sidebar (owner request 2026-11-18, back from 'top'). */
const navLayout: NavLayout = 'side'

/** The event pages that carry the event in the path (`/events/12`, `/events/12/edit`); every other event page carries it as `?eventId=12` or in the router state (`{ eventId: 12 }`). */
const EVENT_PATH = /^\/events\/(\d+)(?:\/|$)/

/** Reads the event of the current page from the path, the query string or the router state: the one place that knows how the pages of this app carry their event. */
const eventIdOfPage: (location: { pathname: string; search: string; state: unknown }) => number | undefined = ({ pathname, search, state }) => {
  const fromPath = toPositiveInt(EVENT_PATH.exec(pathname)?.[1])
  if (fromPath !== undefined) return fromPath
  const fromQuery = toPositiveInt(queryParam(search, 'eventId'))
  if (fromQuery !== undefined) return fromQuery
  if (typeof state === 'object' && state !== null && 'eventId' in state && typeof state.eventId === 'number' && state.eventId > 0) return state.eventId
  return undefined
}

/**
 * The Preview button on every page of an event: the landing page the participants see (`/registration?eventId=` of the participant portal,
 * `event-acutis`), opened in a new tab. It shows only when the portal address is configured (`VITE_PUBLIC_PORTAL_URL`) and the page has an event.
 */
const pagePreview: PagePreviewResolver | null = env.publicPortalUrl === ''
  ? null
  : (location) => {
      const eventId = eventIdOfPage(location)
      return eventId === undefined ? null : { label: 'Preview', href: `${env.publicPortalUrl}/registration?eventId=${idToText(eventId)}` }
    }

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Manager',
  /** The page title of the one module of this app (the Event API). */
  moduleTitle: 'Event',
  pageSizes: [10, 25, 50, 100],
  defaultPageSize: 10,
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png', 'docx', 'xlsx', 'csv'],
  searchDebounceMs: 350,
  authApi,
  profilePath,
  accountPhoto,
  navLayout,
  pagePreview,
  /** Footer links of the sign-in page (Privacy, Terms, Accessibility, Help). Fill in for production; the footer shows only when there are links. */
  supportLinks: [] as readonly { label: string; href: string }[],
} as const
