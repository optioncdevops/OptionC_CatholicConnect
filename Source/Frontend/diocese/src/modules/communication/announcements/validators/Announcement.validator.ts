import { z } from 'zod'
import type { AnnouncementDateRange } from '../types/Announcement.types'

/*
 * Form rules of the Announcements screens: a preview of the API validators (`AnnouncementBaseDTOValidator`, authoritative) with the same limits (the dbo.Announcement column
 * sizes and the audience cap). Whether the title is already used in the diocese, whether the audiences are valid and who may edit are decided by the server.
 */

/** Column sizes of dbo.Announcement (title 200, text 4000) and the most audiences one announcement can address. */
export const ANNOUNCEMENT_FIELD_LIMITS = Object.freeze({ title: 200, content: 4000, audiences: 100 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const ANNOUNCEMENT_MESSAGES = Object.freeze({
  titleRequired: 'Announcement Title Is Required.',
  titleTooLong: 'Announcement Title Is Too Long.',
  contentRequired: 'Announcement Is Required.',
  contentTooLong: 'Announcement Is Too Long.',
  dateFromRequired: 'Date From Is Required.',
  dateToBeforeFrom: 'Date To Cannot Be Before Date From.',
  audienceRequired: 'Post To Is Required.',
  audienceTooMany: 'Too Many Audiences Were Selected.',
  rangeRequired: 'Both From Date And To Date Are Required.',
  rangeBeforeFrom: 'To Date Cannot Be Before From Date.',
} as const)

/** The schema of the announcement form: audience (at least one), title (200), Date From and the text (4,000) are required; Date To is optional and not before Date From. */
export const announcementSchema = z
  .object({
    audienceIds: z.array(z.string()).min(1, ANNOUNCEMENT_MESSAGES.audienceRequired).max(ANNOUNCEMENT_FIELD_LIMITS.audiences, ANNOUNCEMENT_MESSAGES.audienceTooMany),
    title: z.string().trim().min(1, ANNOUNCEMENT_MESSAGES.titleRequired).max(ANNOUNCEMENT_FIELD_LIMITS.title, ANNOUNCEMENT_MESSAGES.titleTooLong),
    dateFrom: z.string().min(1, ANNOUNCEMENT_MESSAGES.dateFromRequired),
    dateTo: z.string(),
    content: z.string().trim().min(1, ANNOUNCEMENT_MESSAGES.contentRequired).max(ANNOUNCEMENT_FIELD_LIMITS.content, ANNOUNCEMENT_MESSAGES.contentTooLong),
  })
  .refine((values) => values.dateTo === '' || values.dateFrom === '' || values.dateTo >= values.dateFrom, { message: ANNOUNCEMENT_MESSAGES.dateToBeforeFrom, path: ['dateTo'] })

/** The message that refuses a Previous Announcements range (both dates are needed, the end not before the start), or `undefined` when the range is acceptable. */
export const validateAnnouncementRange = (range: AnnouncementDateRange): string | undefined => {
  if (range.from === '' || range.to === '') return ANNOUNCEMENT_MESSAGES.rangeRequired
  return range.to < range.from ? ANNOUNCEMENT_MESSAGES.rangeBeforeFrom : undefined
}
