import type { RouteObject } from 'react-router-dom'

/** Certificate Approvals (`/certificate-approvals`, feature 305, phase 16 step C): the certificates the parish issues. */
export const certificateApprovalRoutes: RouteObject[] = [
  { path: 'certificate-approvals', lazy: async () => ({ Component: (await import('../pages/CertificateApprovalsPage')).default }) },
]
