import type { NavLayout } from '@app/components/layout/navTree'
import type { AccountPhotoSource } from '@app/hooks/useAccountPhoto'
import type { ApiService } from './apiRoutes'
import type { PagePreviewResolver } from '@app/components/layout/PageHeader'

/** The API that issues the sign-in token of this app: none yet. The Seminary API is not built, so the prototype layer (`src/prototype`) signs the user in. */
const authApi: ApiService | null = null

/** The route of the signed-in user's own profile page (My Profile, with Change Password), or null when the app has none. */
const profilePath: string | null = '/my-profile'

/** Where the API serves the signed-in user's own photo: none in the prototype, so the avatar shows the initials. */
const accountPhoto: AccountPhotoSource | null = null

/** Where the menu shows on a large screen: 'side' = the left sidebar, 'top' = a bar of section dropdowns under the top bar. */
const navLayout: NavLayout = 'side'

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Connect',
  /** The page title of the one module of this app (the Seminary API). */
  moduleTitle: 'Seminary',
  /** Rows-per-page choices of a list; 25 is the default (an "All" choice is added by a table that holds its whole list). */
  pageSizes: [25, 50, 75, 100],
  defaultPageSize: 25,
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png', 'docx', 'xlsx', 'csv'],
  searchDebounceMs: 350,
  /** Footer links of the sign-in page (Privacy, Terms, Accessibility, Help). Fill in for production; the footer shows only when there are links. */
  supportLinks: [] as readonly { label: string; href: string }[],
  authApi,
  profilePath,
  accountPhoto,
  navLayout,
  /** The Preview button of the page header: this app has none. */
  pagePreview: null as PagePreviewResolver | null,
} as const
