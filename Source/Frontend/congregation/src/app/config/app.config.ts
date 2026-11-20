import type { NavLayout } from '@app/components/layout/navTree'
import type { AccountPhotoSource } from '@app/hooks/useAccountPhoto'
import type { ApiService } from './apiRoutes'

/** The API that issues the sign-in token of this app: the Diocese API (`CongregationAuthentication/SignIn`, decision RC16). */
const authApi: ApiService | null = 'diocese'

/** The controller of the portal sign-in, profile and password actions (README 10.2). */
const authController = 'CongregationAuthentication'

/** The route of the signed-in user's own profile page (the account menu's Profile entry). */
const profilePath: string | null = '/profile'

/** The portal serves no account photo: the header avatar shows the initials. */
const accountPhoto: AccountPhotoSource | null = null

/** Where the menu shows on a large screen: 'side' = the left sidebar, 'top' = a bar of section dropdowns under the top bar. */
const navLayout: NavLayout = 'side'

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Manager',
  /** The page title of the one module of this app (the Congregation portal). */
  moduleTitle: 'Congregation',
  pageSizes: [10, 25, 50, 100],
  defaultPageSize: 10,
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png', 'docx', 'xlsx', 'csv'],
  searchDebounceMs: 350,
  /** Footer links of the sign-in page (Privacy, Terms, Accessibility, Help). Fill in for production; the footer shows only when there are links. */
  supportLinks: [] as readonly { label: string; href: string }[],
  authApi,
  authController,
  profilePath,
  accountPhoto,
  navLayout,
} as const
