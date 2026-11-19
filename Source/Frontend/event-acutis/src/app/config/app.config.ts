import type { PagePreviewResolver } from '@app/components/layout/PageHeader'

/** Static application settings: names, paging defaults. Business rules live on the server. */
export const appConfig = {
  appName: 'Catholic Connect',
  /** The title of this app: the public event portal of the Event API (participants). */
  moduleTitle: 'Event Portal',
  pageSizes: [10, 25, 50, 100],
  defaultPageSize: 10,
  searchDebounceMs: 350,
  /** The defaults of the shared file upload control (the portal has no upload yet). */
  maxFileSizeMb: 10,
  allowedFileExtensions: ['pdf', 'jpg', 'jpeg', 'png'],
  /** The page a visitor who must sign in is sent to. */
  signInPath: '/sign-in',
  /** The Preview button of the page header: this app has none. */
  pagePreview: null as PagePreviewResolver | null,
} as const
