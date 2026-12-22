import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { hasMarkup, richTextLength } from '@app/utilities/richText'

/*
 * Form rules of the Announcements screens: a preview of the API validators (`AnnouncementBaseDTOValidator`, authoritative) with the same limits (the dbo.Announcement column
 * sizes and the audience cap). Whether the title is already used in the diocese, whether the audiences are valid and who may edit are decided by the server.
 */

/** Title 100 (`AnnouncementLimits.TitleMaxLength`, 2026-12-17; the column dbo.Announcement.Title is 200), the text 20,000 characters of HTML (`AnnouncementLimits.ContentMaxLength`; the markup of the editor counts, the column and the procedure parameter are nvarchar(max) since script 698) and the most audiences one announcement can address. */
export const ANNOUNCEMENT_FIELD_LIMITS = Object.freeze({ title: 100, content: 20000, contentText: 1000, audiences: 100 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const ANNOUNCEMENT_MESSAGES = Object.freeze({
  titleRequired: 'Announcement Title Is Required.',
  titleTooLong: 'Announcement Title Is Too Long.',
  titleHasMarkup: 'Announcement Title Cannot Contain HTML Tags.',
  alreadyExpired: 'Date To Cannot Be In The Past.',
  contentRequired: 'Announcement Is Required.',
  contentTooLong: 'Announcement Is Too Long.',
  contentTextTooLong: 'Announcement Must Be 1,000 Characters Or Fewer.',
  dateFromRequired: 'Date From Is Required.',
  dateToBeforeFrom: 'Date To Cannot Be Before Date From.',
  audienceRequired: 'Post To Is Required.',
  audienceTooMany: 'Too Many Audiences Were Selected.',
} as const)

/**
 * The schema of the announcement form: audience (at least one), title (100, no HTML tags), Date From and the rich text (some text left once the tags are removed, at most 20,000 characters of HTML)
 * are required; Date To is optional and not before Date From. A new announcement (`isNew`) may not be over already: its last day (Date To, else Date From) is today or later; an edit is not refused.
 */
export const announcementSchema = (isNew: boolean) => z
  .object({
    audienceIds: z.array(z.string()).min(1, ANNOUNCEMENT_MESSAGES.audienceRequired).max(ANNOUNCEMENT_FIELD_LIMITS.audiences, ANNOUNCEMENT_MESSAGES.audienceTooMany),
    title: z.string().trim().min(1, ANNOUNCEMENT_MESSAGES.titleRequired).max(ANNOUNCEMENT_FIELD_LIMITS.title, ANNOUNCEMENT_MESSAGES.titleTooLong).refine((title) => !hasMarkup(title), ANNOUNCEMENT_MESSAGES.titleHasMarkup),
    dateFrom: z.string().min(1, ANNOUNCEMENT_MESSAGES.dateFromRequired),
    dateTo: z.string(),
    content: z.string().trim().max(ANNOUNCEMENT_FIELD_LIMITS.content, ANNOUNCEMENT_MESSAGES.contentTooLong).refine(hasRichText, ANNOUNCEMENT_MESSAGES.contentRequired)
      .refine((html) => richTextLength(html) <= ANNOUNCEMENT_FIELD_LIMITS.contentText, ANNOUNCEMENT_MESSAGES.contentTextTooLong),
  })
  .refine((values) => values.dateTo === '' || values.dateFrom === '' || values.dateTo >= values.dateFrom, { message: ANNOUNCEMENT_MESSAGES.dateToBeforeFrom, path: ['dateTo'] })
  .refine((values) => !isNew || values.dateFrom === '' || (values.dateTo || values.dateFrom) >= todayIsoDate(), { message: ANNOUNCEMENT_MESSAGES.alreadyExpired, path: ['dateTo'] })
