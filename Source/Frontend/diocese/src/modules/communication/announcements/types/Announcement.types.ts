import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One audience of an announcement or one option of the Post To select (`AnnouncementAudienceResult`): a positive id is a role, a negative id is a special audience (-1 All, -3 Parish, -5 Diocese Ministries Head, -6 Parish Ministries Head). */
export interface AnnouncementAudience {
  id: number
  name: string
}

/** An announcement as the list receives it (`AnnouncementSummaryResult`): `postTo` is the audience names joined, `isAuthor` says whether the signed-in user wrote it. */
export interface AnnouncementSummary {
  id: number
  title: string
  dateFrom: string
  dateTo: string | null
  isAuthor: boolean
  postTo: string
}

/** One announcement with its text (plain text, never HTML) and its audiences (`AnnouncementResult`). */
export interface Announcement {
  id: number
  title: string
  content: string
  dateFrom: string
  dateTo: string | null
  isAuthor: boolean
  audiences: AnnouncementAudience[]
}

/** A date range of the Previous Announcements filter, both as `yyyy-MM-dd` (empty text when not chosen). */
export interface AnnouncementDateRange {
  from: string
  to: string
}

/** The list query: the paging, sort and search of every list, and the optional range of the previous announcements (both dates or none). */
export interface AnnouncementQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** What the announcement form sends (`AnnouncementBaseDTO`); `id` is added by the service on an update. `dateTo` is `null` for an announcement with no end. */
export interface AnnouncementInput {
  title: string
  content: string
  dateFrom: string
  dateTo: string | null
  audienceIds: number[]
}

/** The values of the announcement form: every field is text, the audiences are the ids of the chosen options as text. */
export interface AnnouncementFormValues {
  title: string
  content: string
  dateFrom: string
  dateTo: string
  audienceIds: string[]
}
