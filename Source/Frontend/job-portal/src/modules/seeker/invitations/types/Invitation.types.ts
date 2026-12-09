
/** The query of `Invitation/GetMyInvitations` (`MyInvitationQueryDTO`, PHASE.md JP7 D7-12): Pending only (the API's default) or all, and the paging (page size up to 50). */
export interface MyInvitationQuery {
  pendingOnly: boolean
  pageNumber: number
  pageSize: number
}

/**
 * An invitation received (`MyInvitationResult`, D7-12): the job, the hiring name, the employer (`employerKind` 1 to 3 and `employerId`, the unit), the
 * one-way note (plain text), `sentAt` a UTC instant, the shown `status` (1 Pending, 2 Applied, 3 Not Interested, 5 Closed), `canViewJob` (the job is
 * still visible to the person) and `canAnswer` (Pending, not applied and the job Open: Apply and Not Interested).
 */
export interface MyInvitationRow {
  id: number
  jobId: number
  jobTitle: string
  hiringName: string
  employerKind: number
  employerId: number
  employerName: string
  message: string | null
  sentAt: string
  status: number
  canViewJob: boolean
  canAnswer: boolean
}

/** The paging of `Invitation/GetBlockedEmployers` (`PagedQueryDTO`, page size up to 50). */
export interface BlockedEmployerQuery {
  pageNumber: number
  pageSize: number
}

/** An employer the person blocked (D7-11; `blockedAt` a UTC instant). */
export interface BlockedEmployerRow {
  employerKind: number
  employerId: number
  employerName: string
  blockedAt: string
}

/** `InvitationDeclineDTO` (D7-11): Not Interested, optionally with Do Not Invite Me Again From This Employer. */
export interface InvitationDeclineInput {
  id: number
  blockEmployer: boolean
}

/** `EmployerBlockDTO`: the employer to unblock. */
export interface EmployerBlockInput {
  employerKind: number
  employerId: number
}

/** The Not Interested form. */
export interface DeclineFormValues {
  blockEmployer: boolean
}

/** The filter of My Invitations beside the table state (`'pending'` Pending only, `'all'`). */
export interface MyInvitationFilters {
  show: string
}
