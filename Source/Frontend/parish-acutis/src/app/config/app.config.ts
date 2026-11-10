import type { ApiService } from './apiRoutes'

/** The API that issues the sign-in token of this app, or null while it issues none (only the prototype can sign in). */
const authApi: ApiService | null = null

/** Static application settings: names, paging defaults, upload limits. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Connect',
  /** The page title of the one module of this app (the Parish Acutis API). */
  moduleTitle: 'Parish Acutis',
  pageSizes: [10, 25, 50, 100],
  defaultPageSize: 10,
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png', 'docx', 'xlsx', 'csv'],
  searchDebounceMs: 350,
  /** Footer links of the sign-in page (Privacy, Terms, Accessibility, Help). Fill in for production; the footer shows only when there are links. */
  supportLinks: [] as readonly { label: string; href: string }[],
  authApi,
} as const
