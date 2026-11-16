import type { NavLayout } from '@app/components/layout/navTree'
import type { AccountPhotoSource } from '@app/hooks/useAccountPhoto'
import type { ApiService } from './apiRoutes'

/** The API that issues the sign-in token of this app, or null while it issues none (only the prototype can sign in). */
const authApi: ApiService | null = null

/** The route of the signed-in user's own profile page, or null when the app has none (the account menu then has no Profile entry). */
const profilePath: string | null = null

/** Where the API serves the signed-in user's own photo (the header avatar), or null when the app serves none (the avatar shows the initials). */
const accountPhoto: AccountPhotoSource | null = null

/** Where the menu shows on a large screen: 'side' = the left sidebar, 'top' = a bar of section dropdowns under the top bar. */
const navLayout: NavLayout = 'side'

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Manager',
  /** The page title of the one module of this app (the Event Acutis API). */
  moduleTitle: 'Event Acutis',
  pageSizes: [10, 25, 50, 100],
  defaultPageSize: 10,
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png', 'docx', 'xlsx', 'csv'],
  searchDebounceMs: 350,
  authApi,
  profilePath,
  accountPhoto,
  navLayout,
  /** Footer links of the sign-in page (Privacy, Terms, Accessibility, Help). Fill in for production; the footer shows only when there are links. */
  supportLinks: [] as readonly { label: string; href: string }[],
} as const
