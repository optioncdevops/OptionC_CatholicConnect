import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (an audience). */
export interface AnnouncementLookup {
  id: number
  name: string
}

/** One row of the grid (`AnnouncementListResult`). */
export interface AnnouncementRow {
  id: number
  title: string
  dateFrom: string
  dateTo: string | null
  isDiocese: boolean
  canEdit: boolean
  postTo: string | null
}

/** One announcement (`AnnouncementResult`). */
export interface Announcement {
  id: number
  title: string
  content: string
  dateFrom: string
  dateTo: string | null
  isDiocese: boolean
  canEdit: boolean
  authorName: string | null
  audiences: AnnouncementLookup[]
}

/** The query of the grid: the page and, for the previous announcements, a date range (`yyyy-MM-dd`). */
export interface AnnouncementQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** The values of the form. */
export interface AnnouncementFormValues {
  audienceIds: string[]
  title: string
  dateFrom: string
  dateTo: string
  content: string
}

/** The JSON body of `SaveAnnouncement` (`AnnouncementDTO`). */
export interface AnnouncementInput {
  title: string
  content: string
  dateFrom: string
  dateTo?: string
  audienceIds: number[]
}

/** The JSON body of `UpdateAnnouncement`. */
export interface AnnouncementUpdateInput extends AnnouncementInput {
  id: number
}