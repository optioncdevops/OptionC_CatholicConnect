import type { DocumentReportKey } from '@prototype/api/reportsApi'

export type {
  DocumentReportKey, EvaluationReportCategory, EvaluationReportRow, OrdinationRow, OrdinationsAnswer, ReportDocument, ReportFilters, ReportKey, ReportLookups, StageBySponsorAnswer, StageBySponsorRow,
} from '@prototype/api/reportsApi'

/** What the PDF preview page receives in `location.state`. */
export interface ReportPreviewState {
  report: DocumentReportKey
  id: number
}

/** The pickers of the document reports. */
export interface DocumentPick {
  seminarianId: string | null
  evaluationId: string | null
  placementId: string | null
}
