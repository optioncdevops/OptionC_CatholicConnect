import type { RouteObject } from 'react-router-dom'

/**
 * The reports of phase 13 steps B and C: Birthday Report (feature 72) `/birthday-report`, Member Statistics (74) `/member-statistics`, Member Notes (77)
 * `/member-notes-report`, Parish Member Report (96) `/parish-member-report`, Member Directories (76) `/member-directory` with the family drill-down
 * `/directory-family`, Family Statistics (73) `/family-statistics`, Ministry Members (95, menu "Tags") `/tags`, Parish Ministries Report (97)
 * `/parish-ministry-report`, the sacramental reports of step D (features 79 to 83) `/baptism-report`, `/eucharist-report`, `/confirmation-report`,
 * `/matrimony-report`, `/funeral-report` (the Baptism, Holy Eucharist, Confirmation and Matrimony Reports open the DevExpress certificate of a row at `/baptism-report-certificate`, `/holy-communion-report-certificate`, `/confirmation-report-certificate` and `/matrimony-report-certificate`; the one-time view of a member's approved certificate, phase 16 step C, at `/certificate-view`), the Mailing Labels of step E (feature 71) `/mailing-labels`, the Mass Request Report of Parish phase 14 (feature 75) `/mass-request-report`, the Institution Report of Institutions phase IN4 (feature 128) `/institution-report`, and the print page `/report-print` they open (the paths are the `RoutePath` values of script 054).
 */
export const reportRoutes: RouteObject[] = [
  { path: 'birthday-report', lazy: async () => ({ Component: (await import('../pages/BirthdayReportPage')).default }) },
  { path: 'member-statistics', lazy: async () => ({ Component: (await import('../pages/MemberStatisticsPage')).default }) },
  { path: 'member-notes-report', lazy: async () => ({ Component: (await import('../pages/MemberNotesReportPage')).default }) },
  { path: 'parish-member-report', lazy: async () => ({ Component: (await import('../pages/ParishMemberReportPage')).default }) },
  { path: 'member-directory', lazy: async () => ({ Component: (await import('../pages/MemberDirectoryPage')).default }) },
  { path: 'directory-family', lazy: async () => ({ Component: (await import('../pages/DirectoryFamilyPage')).default }) },
  { path: 'family-statistics', lazy: async () => ({ Component: (await import('../pages/FamilyStatisticsPage')).default }) },
  { path: 'tags', lazy: async () => ({ Component: (await import('../pages/MinistryMembersReportPage')).default }) },
  { path: 'parish-ministry-report', lazy: async () => ({ Component: (await import('../pages/ParishMinistriesReportPage')).default }) },
  { path: 'baptism-report', lazy: async () => ({ Component: (await import('../pages/BaptismReportPage')).default }) },
  { path: 'baptism-report-certificate', lazy: async () => ({ Component: (await import('../pages/BaptismCertificateReportPage')).default }) },
  { path: 'eucharist-report', lazy: async () => ({ Component: (await import('../pages/EucharistReportPage')).default }) },
  { path: 'holy-communion-report-certificate', lazy: async () => ({ Component: (await import('../pages/HolyCommunionCertificateReportPage')).default }) },
  { path: 'confirmation-report', lazy: async () => ({ Component: (await import('../pages/ConfirmationReportPage')).default }) },
  { path: 'confirmation-report-certificate', lazy: async () => ({ Component: (await import('../pages/ConfirmationCertificateReportPage')).default }) },
  { path: 'matrimony-report', lazy: async () => ({ Component: (await import('../pages/MatrimonyReportPage')).default }) },
  { path: 'matrimony-report-certificate', lazy: async () => ({ Component: (await import('../pages/MatrimonyCertificateReportPage')).default }) },
  { path: 'certificate-view', lazy: async () => ({ Component: (await import('../pages/CertificateTicketViewPage')).default }) },
  { path: 'funeral-report', lazy: async () => ({ Component: (await import('../pages/FuneralReportPage')).default }) },
  { path: 'mass-request-report', lazy: async () => ({ Component: (await import('../pages/MassRequestReportPage')).default }) },
  { path: 'institution-report', lazy: async () => ({ Component: (await import('../pages/InstitutionReportPage')).default }) },
  { path: 'institution-compliance', lazy: async () => ({ Component: (await import('../pages/InstitutionComplianceReportPage')).default }) },
  { path: 'mailing-labels', lazy: async () => ({ Component: (await import('../pages/MailingLabelsPage')).default }) },
  { path: 'report-print', lazy: async () => ({ Component: (await import('../pages/ReportPrintPage')).default }) },
]
