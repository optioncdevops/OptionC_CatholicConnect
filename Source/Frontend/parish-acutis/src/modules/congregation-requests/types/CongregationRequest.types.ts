import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The state of a request as the API stores it: 1 Pending, 2 Approved, 3 Rejected, 4 Withdrawn. */
export type CongregationRequestStatus = 1 | 2 | 3 | 4

/** The columns every request output shows (`CongregationRequest/GetRequests`, `GetRequest`). Dates are UTC ISO text. */
export interface CongregationRequestSummary {
  id: number
  dioceseId: number
  dioceseName: string
  congregationType: number
  name: string
  abbreviation: string | null
  provinceName: string | null
  status: CongregationRequestStatus
  requestedAt: string
  reviewedAt: string | null
  reviewNote: string | null
  congregationId: number | null
  congregationName: string | null
  /** The canonical right the diocese stated (1 Pontifical, 2 Diocesan; Approve As New uses it), or `null` when not stated (approved as Pontifical). */
  canonicalRight: number | null
  /** The form the diocese stated (1 Religious Institute, 2 Society Of Apostolic Life), or `null` when not stated (approved as Religious Institute). */
  instituteForm: number | null
  /** Clerical or lay for a men's request, or `null` (women, or not stated). */
  isClerical: boolean | null
}

/** The query of the request list: paging, search, sort and the status, type and diocese filters. */
export interface CongregationRequestListQuery extends PageQuery {
  status?: number
  congregationType?: number
  dioceseId?: number
}

/** One request with the website, notes and who sent it. */
export interface CongregationRequestDetail extends CongregationRequestSummary {
  website: string | null
  notes: string | null
  legacyInstituteId: number | null
  requestedByName: string | null
}

/** A congregation of the master like the request's (same abbreviation, or a name starting with its first word). */
export interface SimilarCongregation {
  id: number
  name: string
  abbreviation: string | null
  canonicalRight: number
  isActive: boolean
  dioceseCount: number
}

/** The review page data (`CongregationRequest/GetRequest`). */
export interface CongregationRequestReview {
  request: CongregationRequestDetail
  similarCongregations: SimilarCongregation[]
}

/** An active congregation of the Link To Existing picker (`Congregation/GetCongregationOptions`). */
export interface LinkCongregationOption {
  id: number
  congregationType: number
  name: string
  abbreviation: string | null
}

/** The answer of an approval: the congregation created or linked and the presence of the requesting diocese. */
export interface CongregationRequestApproval {
  result: number
  congregationId: number | null
  presenceId: number | null
}

/** The values of the Reject dialog. */
export interface RejectFormValues {
  reviewNote: string
}
