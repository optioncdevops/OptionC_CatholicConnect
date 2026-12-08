/**
 * A notice of the signed-in account (`NoticeResult`, PHASE.md JP5 D5-11). `kind` 1 new applications for a job (poster), 2 application withdrawn (poster),
 * 3 status changed (seeker), 4 new message (both), 5 interview proposed (seeker), 6 interview accepted (poster), 7 another time asked (poster),
 * 8 interview canceled (seeker), 9 new jobs for an alert (seeker, JP6 D6-7, `jobAlertId`), 10 an invitation to apply (seeker, JP7 D7-10, `jobId`; it leads to My Invitations). `text` is the sentence the API built from its catalog (shown unchanged, F-11); `createdAt` a UTC instant; the target is
 * the job (kind 1), the alert (kind 9) or the application.
 */
export interface NoticeRow {
  id: number
  kind: number
  text: string
  createdAt: string
  isRead: boolean
  jobId: number | null
  applicationId: number | null
  /** The alert of a kind-9 notice (JP6); `null` otherwise. */
  jobAlertId?: number | null
}

/** The query of `Notice/GetNotices` (`NoticeQueryDTO`): unread only and the paging (page size up to 50). */
export interface NoticeQuery {
  unreadOnly?: boolean
  pageNumber: number
  pageSize: number
}

/** The answer of `Notice/GetUnreadNoticeCount`. */
export interface UnreadNoticeCount {
  count: number
}

/** The filter of the list beside the table state (`'true'` unread only, `''` all). */
export interface NoticeFilters {
  unreadOnly: string
}

/** Where a notice leads: the route and its `location.state` (rule F-22; none for My Invitations, kind 10). */
export interface NoticeTarget {
  path: string
  state?: { id: number } | { jobId: number }
}
