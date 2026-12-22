import type { PagePreviewResolver } from '@app/components/layout/PageHeader'
import type { NavLayout } from '@app/components/layout/navTree'
import type { AccountPhotoSource } from '@app/hooks/useAccountPhoto'
import type { BrandingSource } from '@app/hooks/useBranding'
import type { ApiService } from './apiRoutes'

/** The API that issues the sign-in token of this app: the Event API (Authentication/SignIn, decision EV2 of Doc/Migration/Event/README.md). */
const authApi: ApiService | null = 'event'

/** The route of the signed-in user's own profile page, or null when the app has none (the account menu then has no Profile entry). */
const profilePath: string | null = '/profile'

/** Where the API serves the signed-in user's own photo (the header avatar), or null when the app serves none (the avatar shows the initials). */
const accountPhoto: AccountPhotoSource | null = null

/** Where the API serves the organization's logo (the header chip, report prints) and banners (the dashboard carousel), or null when the app has none (the header shows a church tile). */
const branding: BrandingSource | null = null

/** Where the menu shows on a large screen: 'top' = a bar of section dropdowns under the top bar, 'side' = the left sidebar (owner request 2026-11-18, back from 'top'). */
const navLayout: NavLayout = 'side'

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'EventGive',
  /** The page title of the one module of this app (the Event API). */
  moduleTitle: 'Event',
  pageSizes: [10, 25, 50, 100],
  defaultPageSize: 25,
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png', 'docx', 'xlsx', 'csv'],
  searchDebounceMs: 350,
  authApi,
  profilePath,
  accountPhoto,
  branding,
  navLayout,
  /** No Preview button on the event pages (owner request 2026-11-30): the public preview is the Public Preview icon of the Events grid. */
  pagePreview: undefined as PagePreviewResolver | undefined,
  /** Footer links of the sign-in page (Privacy, Terms, Accessibility, Help). Fill in for production; the footer shows only when there are links. */
  supportLinks: [] as readonly { label: string; href: string }[],
} as const
