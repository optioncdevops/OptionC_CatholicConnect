import type { NavLayout } from '@app/components/layout/navTree'
import type { AccountPhotoSource } from '@app/hooks/useAccountPhoto'
import type { BrandingSource } from '@app/hooks/useBranding'
import type { ApiService } from './apiRoutes'
import type { PagePreviewResolver } from '@app/components/layout/PageHeader'

/**
 * The API that issues the sign-in token of this app: the Job Portal API, through the CFR launch (`Authentication/AuthenticateLaunch`) and, since JP0b, the
 * password of the parish site (`Authentication/SignIn`), both in module `sign-in`. Its answer is an account and a portal role, not the shared `SignInAnswer`,
 * and it has no role switch, so the shared `authService` is not used (a person with several accounts switches with `ChooseAccount`).
 */
const authApi: ApiService | null = 'jobPortal'

/** The route of the signed-in user's own profile page, or null when the app has none (the account menu then has no Profile entry). */
const profilePath: string | null = null

/** Where the API serves the signed-in user's own photo (the header avatar), or null when the app serves none (the avatar shows the initials). */
const accountPhoto: AccountPhotoSource | null = null

/** Where the API serves the organization's logo (the header chip, report prints) and banners (the dashboard carousel), or null when the app has none (the header shows a church tile). */
const branding: BrandingSource | null = null

/** Where the menu shows on a large screen: 'side' = the left sidebar, 'top' = a bar of section dropdowns under the top bar. */
const navLayout: NavLayout = 'side'

/** The Job Portal portal roles that post jobs (2 Diocese Poster, 3 Parish Poster, 4 Organization Poster); 1 Job Seeker does not. */
const posterRoles: readonly number[] = Object.freeze([2, 3, 4])

/**
 * True when a portal role posts jobs: the menu shows the Hiring pages and the router's poster guard lets them open. It only hides pages; the Job Portal API
 * checks the role on every call (`[PosterAccess]`, a 403 for a Job Seeker).
 */
export const isPosterRole = (roleId: number | null | undefined): boolean => typeof roleId === 'number' && posterRoles.includes(roleId)

/** The Job Portal portal role of a person looking for work (1 Job Seeker): the only role with My Profile, My Résumés and Job Preferences (JP3). */
const seekerRole = 1

/**
 * True when a portal role is the Job Seeker: the menu shows the seeker pages and the router's seeker guard lets them open. It only hides pages; the Job
 * Portal API checks the role on every call (`[SeekerAccess]`, a 403 for a poster).
 */
export const isSeekerRole = (roleId: number | null | undefined): boolean => roleId === seekerRole

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Manager',
  /** The page title of the one module of this app (the Job Portal API). */
  moduleTitle: 'Job Portal',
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
  branding,
  navLayout,
  /** The Preview button of the page header: this app has none. */
  pagePreview: null as PagePreviewResolver | null,
  /** The portal roles that post jobs (see `isPosterRole`). */
  posterRoles,
} as const
