import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The status of one certificate (Parish API `CertificateItemState`): 1 Pending, 2 Approved, 3 Rejected, 4 Viewed, 5 Cancelled, 6 Returned For Correction. */
export type CertificateApprovalStatus = 1 | 2 | 3 | 4 | 5 | 6

/** One certificate the parish issues (`GetCertificateApprovals`). */
export interface CertificateApprovalRow {
  id: number
  requestId: number
  code: string
  requestedAt: string
  requesterName: string | null
  purpose: string
  kind: number
  kindName: string
  entryId: number
  entryCode: string | null
  memberId: number
  memberName: string | null
  issuingParishId: number
  issuingParishName: string
  status: CertificateApprovalStatus
  statusName: string
  decidedAt: string | null
  decisionNote: string | null
  viewedAt: string | null
  reissueCount: number
}

/** One action of the history of a certificate (`GetCertificateApprovalHistory`). */
export interface CertificateApprovalHistoryRow {
  id: number
  action: number
  note: string | null
  byName: string | null
  at: string
}

/** The query of the grid. */
export interface CertificateApprovalQuery extends PageQuery {
  status?: CertificateApprovalStatus
}

/** An approval (the note is optional), a rejection, a return for correction or a reissue (the reason is required). */
export interface CertificateDecisionInput {
  itemId: number
  note?: string
}

/** What the decision dialog does. */
export type CertificateDecision = 'approve' | 'reject' | 'return' | 'reissue'

/** The field of the decision dialog. */
export interface CertificateDecisionFormValues {
  note: string
}
