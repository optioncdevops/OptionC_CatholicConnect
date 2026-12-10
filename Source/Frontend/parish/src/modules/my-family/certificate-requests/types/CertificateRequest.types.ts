import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The certificates a member may ask for (Parish API `CertificateKind`): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony. */
export type CertificateKind = 1 | 2 | 3 | 4

/** The status of one certificate of a request (Parish API `CertificateItemState`): 1 Pending, 2 Approved, 3 Rejected, 4 Viewed, 5 Cancelled, 6 Returned For Correction. */
export type CertificateItemStatus = 1 | 2 | 3 | 4 | 5 | 6

/** A register entry the member may ask a certificate for (`GetCertificateEntries`). */
export interface CertificateEntry {
  kind: CertificateKind
  kindName: string
  entryId: number
  memberId: number
  memberName: string
  sacramentDate: string | null
  code: string
  issuingParishName: string
  hasOpenItem: boolean
}

/** One certificate of the member's requests (`GetMyCertificateRequests`). */
export interface CertificateItemRow {
  id: number
  requestId: number
  code: string
  requestedAt: string
  requesterName: string | null
  purpose: string
  kind: CertificateKind
  kindName: string
  entryId: number
  entryCode: string | null
  memberId: number
  memberName: string | null
  issuingParishId: number
  issuingParishName: string
  status: CertificateItemStatus
  statusName: string
  decidedAt: string | null
  decisionNote: string | null
  viewedAt: string | null
  reissueCount: number
}

/** One action of the history of a certificate (`GetMyCertificateRequestHistory`): 1 requested, 2 approved, 3 rejected, 4 viewed, 5 reissued, 6 cancelled, 7 view released, 8 returned, 9 resubmitted. */
export interface CertificateHistoryRow {
  id: number
  action: number
  note: string | null
  byName: string | null
  at: string
}

/** The query of the grid. */
export interface CertificateRequestQuery extends PageQuery {
  status?: CertificateItemStatus
}

/** A new request (`SaveCertificateRequest`). */
export interface CertificateRequestInput {
  purpose: string
  remarks?: string
  items: { kind: CertificateKind; entryId: number }[]
}

/** One certificate: cancel and view ticket. */
export interface CertificateItemInput {
  itemId: number
}

/** The resubmit of a returned certificate (`ResubmitCertificateRequestItem`): the corrected purpose and remarks of the request. */
export interface CertificateResubmitInput extends CertificateItemInput {
  purpose: string
  remarks?: string
}

/** The single-use view ticket of an approved certificate (`IssueCertificateTicket`). */
export interface CertificateTicket {
  ticketId: string
  kind: CertificateKind
  templateCode: string | null
}

/** The fields of the New Request form. */
export interface CertificateRequestFormValues {
  purpose: string
  remarks: string
}
