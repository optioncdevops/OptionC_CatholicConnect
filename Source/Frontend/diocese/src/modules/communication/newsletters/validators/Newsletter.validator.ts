import { z } from 'zod'
import { hasMarkup } from '@app/utilities/richText'
import { megabytesToBytes } from '@app/utilities/fileSize'
import type { NewsletterUploadKind } from '../types/Newsletter.types'

/** The column sizes of dbo.Newsletter and the rules of the Newsletter validators (DPCommon, Newsletter contract section 1); the API is authoritative. */
export const NEWSLETTER_FIELD_LIMITS = Object.freeze({ title: 200, issuePeriod: 100, shortDescription: 500, url: 500 } as const)

/** The file rules of the API: one issue file PDF, PNG or JPEG and one cover JPEG or PNG, each at most 1 MB on this form (the API allows 10 MB and 5 MB). */
export const NEWSLETTER_FILE_LIMITS = Object.freeze({
  issueFile: { maxSizeMb: 1, extensions: ['pdf', 'png', 'jpg', 'jpeg'] },
  cover: { maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] },
} as const)

/** The statuses (`Status`): 1 Draft, 2 Published, 3 Archived. */
export const NEWSLETTER_STATUS = Object.freeze({ draft: '1', published: '2', archived: '3' } as const)

/** The source types (`SourceType`): 1 an uploaded file, 2 an external link. */
export const NEWSLETTER_SOURCE_TYPE = Object.freeze({ file: '1', link: '2' } as const)

/** The kind of the issue file (`Kind` of dbo.NewsletterFile). */
export const NEWSLETTER_FILE_KIND = Object.freeze({ issueFile: 2 } as const)

/** The number of years the Year filter offers, counted back from the current year. */
export const NEWSLETTER_YEAR_COUNT = 20

/** The statuses of the form and the Status filter. */
export const NEWSLETTER_STATUS_OPTIONS = Object.freeze([
  { value: NEWSLETTER_STATUS.draft, label: 'Draft' }, { value: NEWSLETTER_STATUS.published, label: 'Published' }, { value: NEWSLETTER_STATUS.archived, label: 'Archived' },
] as const)

/** The source types of the form. */
export const NEWSLETTER_SOURCE_TYPE_OPTIONS = Object.freeze([{ value: NEWSLETTER_SOURCE_TYPE.file, label: 'File' }, { value: NEWSLETTER_SOURCE_TYPE.link, label: 'External Link' }] as const)

/** The texts of the form and file rules, the same as the server's (`DPCommonMessageCatalog`; Status, Publish At, Expires At and Parishes as News). */
export const NEWSLETTER_MESSAGES = Object.freeze({
  expiresAtInPast: 'Expires At Cannot Be In The Past.',
  titleHasMarkup: 'Title Cannot Contain HTML Tags.',
  publicationRequired: 'Publication Is Required.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 200 Characters Or Fewer.',
  issuePeriodTooLong: 'Issue Period Must Be 100 Characters Or Fewer.',
  issueDateInvalid: 'Issue Date Is Required And Must Be A Valid Date.',
  shortDescriptionTooLong: 'Short Description Must Be 500 Characters Or Fewer.',
  sourceTypeInvalid: 'Source Type Is Not Valid.',
  externalUrlRequired: 'External Link Is Required For An External Link Newsletter.',
  externalUrlInvalid: 'External Link Must Be A Valid Http Or Https Link Of At Most 500 Characters.',
  statusInvalid: 'Status Is Not Valid.',
  publishAtRequired: 'Publish Date Is Required.',
  expiresAtBeforePublishAt: 'Expires At Must Be After Publish At.',
  parishesRequired: 'Select All Parishes Or At Least One Parish.',
  issueFileTooLarge: 'Newsletter File Must Be 1 MB Or Smaller.',
  issueFileInvalidType: 'Newsletter File Must Be A PDF, PNG Or JPEG File.',
  coverTooLarge: 'Cover Must Be 1 MB Or Smaller.',
  coverInvalidType: 'Cover Must Be A PNG Or JPEG Image.',
  fileRequiredToPublish: 'Upload The Newsletter File Before Publishing.',
} as const)

/** An absolute http or https address (the API checks the same with `Uri`). */
const WEB_ADDRESS = /^https?:\/\/[^\s/$.?#].[^\s]*$/i

/** The source types the API accepts. */
const SOURCE_TYPES: readonly string[] = [NEWSLETTER_SOURCE_TYPE.file, NEWSLETTER_SOURCE_TYPE.link]

/**
 * Whether a newsletter of this status and source type needs its issue file: the server stores a Published File newsletter only once its file is there (procedure
 * result -9, "Upload The Newsletter File Before Publishing."), and never on an insert, so the form saves it as a Draft, sends the file, then saves the chosen status.
 */
export const isFileRequiredToPublish = (status: string, sourceType: string): boolean => status === NEWSLETTER_STATUS.published && sourceType === NEWSLETTER_SOURCE_TYPE.file

/** The extension of a file name in lower case (`issue.PDF` gives `pdf`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/**
 * The problem of a queued upload (`issueFile` or `cover`), or `undefined`: the issue file a PDF, PNG or JPEG of at most 1 MB, the cover a PNG or JPEG of at most
 * 1 MB, one file each (a new one replaces the stored one). The dropzone rejects a wrong type or size with the same limits; the server checks the bytes again.
 */
export const validateNewsletterFiles = (files: File[], kind: NewsletterUploadKind): string | undefined => {
  const isIssueFile = kind === 'issueFile'
  const rules = isIssueFile ? NEWSLETTER_FILE_LIMITS.issueFile : NEWSLETTER_FILE_LIMITS.cover
  for (const file of files) {
    if (!(rules.extensions as readonly string[]).includes(extensionOf(file.name))) return isIssueFile ? NEWSLETTER_MESSAGES.issueFileInvalidType : NEWSLETTER_MESSAGES.coverInvalidType
    if (file.size > megabytesToBytes(rules.maxSizeMb)) return isIssueFile ? NEWSLETTER_MESSAGES.issueFileTooLarge : NEWSLETTER_MESSAGES.coverTooLarge
  }
  return undefined
}

/** The queued files of one upload control: at most one file, checked by `validateNewsletterFiles`. */
const queuedFiles = (kind: NewsletterUploadKind) =>
  z.array(z.instanceof(File)).superRefine((files, ctx) => {
    const message = validateNewsletterFiles(files, kind)
    if (message) ctx.addIssue({ code: 'custom', message })
  })

/** The support list a publication is quick-added to (`SupportData/SaveSupportData` `supportDataId`): 8 Newsletter Publication. */
export const NEWSLETTER_SUPPORT_LIST = Object.freeze({ publication: 8 } as const)

/** The column size of a quick-added publication (`dbo.NewsletterPublication.Name`, the Diocese Data Acquisition limit); the API is authoritative. */
export const NEWSLETTER_PUBLICATION_FIELD_LIMITS = Object.freeze({ name: 100 } as const)

/** The texts of the quick add of a publication. */
export const NEWSLETTER_PUBLICATION_MESSAGES = Object.freeze({
  nameRequired: 'Publication Is Required.',
  nameTooLong: 'Publication Must Be 100 Characters Or Fewer.',
} as const)

/** Add Publication (the + beside Publication): the name only; the server also refuses a name the diocese already has. */
export const newsletterPublicationSchema = z.object({
  name: z.string().trim().min(1, NEWSLETTER_PUBLICATION_MESSAGES.nameRequired).max(NEWSLETTER_PUBLICATION_FIELD_LIMITS.name, NEWSLETTER_PUBLICATION_MESSAGES.nameTooLong),
})

/**
 * The schema of the form: a preview of the API validators with the same texts. The external link counts only for an External Link newsletter (the form hides it
 * otherwise and the mapping sends null); the parishes are required when All Parishes is off (the Diocese controller's rule, as News). A Published File newsletter
 * needs its issue file, stored (`hasIssueFile`) or queued in the form (the server's rule, "Upload The Newsletter File Before Publishing.").
 */
export const newsletterSchema = (hasIssueFile: boolean, isNew: boolean) => z
  .object({
    publicationId: z.string().min(1, NEWSLETTER_MESSAGES.publicationRequired),
    title: z.string().trim().min(1, NEWSLETTER_MESSAGES.titleRequired).max(NEWSLETTER_FIELD_LIMITS.title, NEWSLETTER_MESSAGES.titleTooLong).refine((value) => !hasMarkup(value), NEWSLETTER_MESSAGES.titleHasMarkup),
    issuePeriod: z.string().trim().max(NEWSLETTER_FIELD_LIMITS.issuePeriod, NEWSLETTER_MESSAGES.issuePeriodTooLong),
    issueDate: z.string().min(1, NEWSLETTER_MESSAGES.issueDateInvalid),
    shortDescription: z.string().trim().max(NEWSLETTER_FIELD_LIMITS.shortDescription, NEWSLETTER_MESSAGES.shortDescriptionTooLong),
    sourceType: z.string().refine((value) => SOURCE_TYPES.includes(value), NEWSLETTER_MESSAGES.sourceTypeInvalid),
    externalUrl: z.string().trim(),
    isCurrent: z.boolean(),
    status: z.string().min(1, NEWSLETTER_MESSAGES.statusInvalid),
    newsletterId: z.string(),
    publishAt: z.string(),
    expiresAt: z.string(),
    isFeatured: z.boolean(),
    allParishes: z.boolean(),
    parishIds: z.array(z.string()),
    roleIds: z.array(z.string()),
    cover: queuedFiles('cover'),
    issueFile: queuedFiles('issueFile'),
  })
  .superRefine((v, ctx) => {
    // On add only, a set Expires At must lie ahead (the server skips it when Expires At is not after Publish At, which the rule below reports).
    if (isNew && v.expiresAt !== '' && !(v.publishAt !== '' && v.expiresAt <= v.publishAt) && new Date(v.expiresAt).getTime() <= Date.now()) ctx.addIssue({ code: 'custom', path: ['expiresAt'], message: NEWSLETTER_MESSAGES.expiresAtInPast })
    if (v.sourceType === NEWSLETTER_SOURCE_TYPE.link) {
      if (v.externalUrl === '') ctx.addIssue({ code: 'custom', path: ['externalUrl'], message: NEWSLETTER_MESSAGES.externalUrlRequired })
      else if (v.externalUrl.length > NEWSLETTER_FIELD_LIMITS.url || !WEB_ADDRESS.test(v.externalUrl)) ctx.addIssue({ code: 'custom', path: ['externalUrl'], message: NEWSLETTER_MESSAGES.externalUrlInvalid })
    }
    // A draft needs no Publish Date; a published or archived newsletter does.
    if (v.status !== NEWSLETTER_STATUS.draft && v.publishAt === '') ctx.addIssue({ code: 'custom', path: ['publishAt'], message: NEWSLETTER_MESSAGES.publishAtRequired })
    if (v.publishAt !== '' && v.expiresAt !== '' && v.expiresAt <= v.publishAt) ctx.addIssue({ code: 'custom', path: ['expiresAt'], message: NEWSLETTER_MESSAGES.expiresAtBeforePublishAt })
    if (!v.allParishes && v.parishIds.length === 0) ctx.addIssue({ code: 'custom', path: ['parishIds'], message: NEWSLETTER_MESSAGES.parishesRequired })
    if (isFileRequiredToPublish(v.status, v.sourceType) && !hasIssueFile && v.issueFile.length === 0) ctx.addIssue({ code: 'custom', path: ['issueFile'], message: NEWSLETTER_MESSAGES.fileRequiredToPublish })
  })
