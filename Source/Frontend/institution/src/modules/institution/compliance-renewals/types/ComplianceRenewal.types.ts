import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The kind of an item: 1 Safe Environment, 2 Licence, 3 Certification, 4 Catechist Certification. */
export type ComplianceItemKind = 1 | 2 | 3 | 4

/** The status of an item: 1 Later, 2 Due Soon (within 90 days), 3 Overdue. */
export type ComplianceItemStatus = 1 | 2 | 3

/** One item of the Compliance Renewals list (`ComplianceRenewal/GetComplianceRenewals`): a renewal or expiry date of a current staff person. */
export interface ComplianceRenewalRow {
  itemKind: ComplianceItemKind
  itemId: number
  staffId: number
  firstName: string | null
  lastName: string | null
  itemName: string
  dueOn: string
  daysLeft: number
  status: ComplianceItemStatus
}

/** The counts above the list (`ComplianceRenewal/GetComplianceSummary`). */
export interface ComplianceSummary {
  overdue: number
  dueIn30: number
  dueIn60: number
  dueIn90: number
  safeEnvironmentExpired: number
  safeEnvironmentNotCleared: number
  currentStaff: number
}

/** The query of the list: paging, search, sort, the window (1 overdue only; 30, 60, 90 days; none = overdue and the next 90 days) and the item kind. */
export interface ComplianceRenewalQuery extends PageQuery {
  window?: number
  itemKind?: number
}
