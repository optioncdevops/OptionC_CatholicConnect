import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The safe-environment counts of the current staff of one institution or of the whole scope (`InstitutionComplianceCountsResult`, Institutions phase IN5). Counts only. */
export interface InstitutionComplianceCounts {
  currentStaff: number
  compliant: number
  dueSoon: number
  expired: number
  notCleared: number
}

/** One row of the Safe Environment Compliance report (`InstitutionComplianceRowResult`): the institution and its counts; no person's name or date. */
export interface InstitutionComplianceRow extends InstitutionComplianceCounts {
  id: number
  name: string
  code: string | null
  institutionTypeName: string
  sponsorKind: number
  ownerName: string
  compliantPercent: number
}

/** The totals of the whole scope (`InstitutionComplianceSummaryResult`). */
export interface InstitutionComplianceSummary extends InstitutionComplianceCounts {
  institutions: number
  institutionsNeedingAttention: number
}

/** The query of the report (`InstitutionComplianceQueryDTO`): the page, search and sort and the filters; the scope comes from the token. */
export interface InstitutionComplianceQuery extends PageQuery {
  sponsorKind?: number
  institutionTypeId?: number
  complianceStatus?: number
}

/** The filter row as the selects hold it (the value as text, '' = all). */
export interface InstitutionComplianceFilter {
  sponsorKind: string
  institutionTypeId: string
  complianceStatus: string
}
