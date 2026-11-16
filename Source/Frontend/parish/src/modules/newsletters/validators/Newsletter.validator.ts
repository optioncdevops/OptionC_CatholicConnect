import { z } from 'zod'

/** The column size of Parish.Newsletter (script 093) and the rules of `NewsletterDTOValidator`; the API is authoritative. */
export const NEWSLETTER_FIELD_LIMITS = Object.freeze({ name: 200 } as const)

/** The file rules of the API (P57): a PDF, JPEG or PNG of at most 5 MB, checked again on the bytes by the server. */
export const NEWSLETTER_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['pdf', 'jpg', 'jpeg', 'png'] } as const)

/** The texts of the form rules (the same as the API validator). */
export const NEWSLETTER_MESSAGES = Object.freeze({
  nameRequired: 'Newsletter Name Is Required.',
  nameTooLong: 'Newsletter Name Must Be 200 Characters Or Fewer.',
  dateFromRequired: 'Date From Is Required.',
  dateToBeforeFrom: 'Date To Must Be On Or After Date From.',
  fileRequired: 'File Is Required.',
} as const)

/** The schema of the dialog: a file is required for a new newsletter only (an edit keeps the current file when none is chosen). */
export const newsletterSchema = (isNew: boolean) =>
  z
    .object({
      name: z.string().trim().min(1, NEWSLETTER_MESSAGES.nameRequired).max(NEWSLETTER_FIELD_LIMITS.name, NEWSLETTER_MESSAGES.nameTooLong),
      dateFrom: z.string().min(1, NEWSLETTER_MESSAGES.dateFromRequired),
      dateTo: z.string(),
      file: z.array(z.instanceof(File)),
    })
    .superRefine((v, ctx) => {
      if (v.dateFrom !== '' && v.dateTo !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: NEWSLETTER_MESSAGES.dateToBeforeFrom })
      if (isNew && v.file.length === 0) ctx.addIssue({ code: 'custom', path: ['file'], message: NEWSLETTER_MESSAGES.fileRequired })
    })