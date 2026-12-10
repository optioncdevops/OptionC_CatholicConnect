import type { RouteObject } from 'react-router-dom'

/** The Certificate Requests of the Member Portal (`/certificate-requests`, menu "My Family", feature 304, phase 16 step C). */
export const certificateRequestRoutes: RouteObject[] = [
  { path: 'certificate-requests', lazy: async () => ({ Component: (await import('../pages/CertificateRequestsPage')).default }) },
]
