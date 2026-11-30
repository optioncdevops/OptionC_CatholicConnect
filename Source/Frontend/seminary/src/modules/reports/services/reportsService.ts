import { reportsApi, type DocumentReportKey, type ReportFilters } from '@prototype/api/reportsApi'

/** Reports: tables, charts and PDF previews of the seminary (an Admin) or of the assigned seminarians (a Formator). Answers from the prototype layer. */
export const reportsService = {
  lookups: () => reportsApi.lookups(),
  stageBySponsor: (filters: ReportFilters) => reportsApi.stageBySponsor(filters),
  evaluationsDue: (filters: ReportFilters) => reportsApi.evaluationsDue(filters),
  ordinations: (filters: ReportFilters) => reportsApi.ordinations(filters),
  document: (report: DocumentReportKey, id: number) => reportsApi.document(report, id),
}
