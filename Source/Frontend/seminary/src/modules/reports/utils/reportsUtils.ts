import type { BadgeTone } from '@app/components/ui'
import type { DocumentPick, EvaluationReportCategory, ReportFilters, ReportKey } from '../types/Reports.types'

export const REPORT_PATHS = { list: '/reports', preview: '/report-preview' } as const

/** The reports in the order of the list; `document` reports open a PDF preview, the others show a table (and a chart) with Export. */
export const REPORTS: readonly { key: ReportKey; label: string; description: string; document: boolean }[] = [
  { key: 'stageBySponsor', label: 'Seminarians By Stage And Sponsor', description: 'Seminarians in formation by stage, one line per sponsor, with a chart.', document: false },
  { key: 'evaluationsDue', label: 'Evaluations Due', description: 'Evaluations due, missing (no evaluation in the cycle) and awaiting the sponsor\'s acknowledgment.', document: false },
  { key: 'releasedEvaluation', label: 'Released Evaluation', description: 'Pick a seminarian and a cycle: the released report as the sponsor received it.', document: true },
  { key: 'transcript', label: 'Transcript', description: 'Pick a seminarian: his completed courses, credit hours and grades.', document: true },
  { key: 'internshipEvaluation', label: 'Internship Evaluation', description: 'Pick a placement: the supervisor\'s evaluation and the hours.', document: true },
  { key: 'ordinations', label: 'Expected Ordinations By Year', description: 'Diaconate and priesthood by year and sponsor (received, planned and expected).', document: false },
]

export const EMPTY_REPORT_FILTERS: ReportFilters = { year: null, stage: null, yearLevel: null, sponsorId: null, formatorId: null }

export const EMPTY_DOCUMENT_PICK: DocumentPick = { seminarianId: null, evaluationId: null, placementId: null }

export const CATEGORY_TONE: Record<EvaluationReportCategory, BadgeTone> = { Due: 'warning', Missing: 'danger', 'Awaiting Acknowledgment': 'info' }

export const CATEGORY_OPTIONS = (['Due', 'Missing', 'Awaiting Acknowledgment'] satisfies EvaluationReportCategory[]).map((category) => ({ value: category, label: category }))
