import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'

/** The column sizes of script 092 and the rules of `AnnouncementDTOValidator`; the API is authoritative. */
export const ANNOUNCEMENT_FIELD_LIMITS = Object.freeze({ title: 200, content: 20000, audiencesMax: 20 } as const)

/** The texts of the form rules (the same as the API validator). */
export const ANNOUNCEMENT_MESSAGES = Object.freeze({
  postToRequired: 'Post To Is Required.',
  postToTooMany: 'At Most 20 Audiences Can Be Chosen.',
  titleRequired: 'Announcement Title Is Required.',
  titleTooLong: 'Announcement Title Must Be 200 Characters Or Fewer.',
  dateFromRequired: 'Date From Is Required.',
  dateToBeforeFrom: 'Date To Must Be On Or After Date From.',
  contentRequired: 'Announcement Is Required.',
  contentTooLong: 'Announcement Must Be 20000 Characters Or Fewer.',
} as const)

/** The schema of the form: a preview of the API validator with the same texts; the server also checks the audiences and the title per parish. */
export const announcementSchema = z
  .object({
    audienceIds: z.array(z.string()).min(1, ANNOUNCEMENT_MESSAGES.postToRequired).max(ANNOUNCEMENT_FIELD_LIMITS.audiencesMax, ANNOUNCEMENT_MESSAGES.postToTooMany),
    title: z.string().trim().min(1, ANNOUNCEMENT_MESSAGES.titleRequired).max(ANNOUNCEMENT_FIELD_LIMITS.title, ANNOUNCEMENT_MESSAGES.titleTooLong),
    dateFrom: z.string().min(1, ANNOUNCEMENT_MESSAGES.dateFromRequired),
    dateTo: z.string(),
    content: z.string().trim().max(ANNOUNCEMENT_FIELD_LIMITS.content, ANNOUNCEMENT_MESSAGES.contentTooLong).refine(hasRichText, ANNOUNCEMENT_MESSAGES.contentRequired),
  })
  .superRefine((v, ctx) => {
    if (v.dateFrom !== '' && v.dateTo !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: ANNOUNCEMENT_MESSAGES.dateToBeforeFrom })
  })