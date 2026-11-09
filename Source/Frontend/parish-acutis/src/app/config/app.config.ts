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
} as const
