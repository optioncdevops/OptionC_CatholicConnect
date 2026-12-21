import { z } from 'zod'
import { richTextLength } from '@app/utilities/richText'
import { megabytesToBytes } from '@app/utilities/fileSize'
import type { CircularFile } from '../types/Circular.types'

/** The column sizes of dbo.Circular and the rules of the Circular validators (DPCommon, Circulars contract section 1); the API is authoritative. */
export const CIRCULAR_FIELD_LIMITS = Object.freeze({ circularNumber: 50, title: 200, shortDescription: 500, content: 100000, contentText: 1000, readOutInstruction: 300 } as const)
/** The characters a circular number may hold (`CIR/2026/001`, `2026-14`): the same rule as `CircularLimits.CircularNumberPattern` of the API. */
export const CIRCULAR_NUMBER_PATTERN = /^[A-Za-z0-9 ./-]*$/

/** The file rules of the API: one circular file PDF of at most 10 MB, at most 10 attachments PDF, PNG or JPEG of at most 10 MB each. */
export const CIRCULAR_FILE_LIMITS = Object.freeze({
  circularFile: { maxSizeMb: 10, extensions: ['pdf'], maxCount: 1 },
  attachment: { maxSizeMb: 10, extensions: ['pdf', 'png', 'jpg', 'jpeg'], maxCount: 10 },
} as const)

/** The longest file name the API accepts (the `FileName` column, 255 characters). */
export const CIRCULAR_FILE_NAME_MAX_LENGTH = 255

/** The statuses (`Status`): 1 Draft, 2 Published, 3 Withdrawn. */
export const CIRCULAR_STATUS = Object.freeze({ draft: '1', published: '2', withdrawn: '3' } as const)

/** The kinds of a circular file (`Kind` of dbo.CircularFile): 1 an attachment, 2 the circular file. */
export const CIRCULAR_FILE_KIND = Object.freeze({ attachment: 1, circularFile: 2 } as const)

/** The statuses of the form: Withdraw and Republish are row and view actions, never a form choice. */
export const CIRCULAR_FORM_STATUS_OPTIONS = Object.freeze([{ value: CIRCULAR_STATUS.draft, label: 'Draft' }, { value: CIRCULAR_STATUS.published, label: 'Published' }] as const)

/** The statuses of the Status filter. */
export const CIRCULAR_STATUS_OPTIONS = Object.freeze([...CIRCULAR_FORM_STATUS_OPTIONS, { value: CIRCULAR_STATUS.withdrawn, label: 'Withdrawn' }] as const)

/** The Source filter of the Parish portal (`@Source`: 0 all, 1 the parish's own, 2 the diocese's). */
export const CIRCULAR_SOURCE_OPTIONS = Object.freeze([{ value: '0', label: 'All' }, { value: '1', label: 'Parish' }, { value: '2', label: 'Diocese' }] as const)

/** The texts of the form and file rules, the same as the server's (`DPCommonMessageCatalog`; Status, Publish At, Expires At and the content as News). */
export const CIRCULAR_MESSAGES = Object.freeze({
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 200 Characters Or Fewer.',
  issueDateInvalid: 'Issue Date Is Required And Must Be A Valid Date.',
  issuedByRequired: 'Issued By Is Required.',
  categoryRequired: 'Category Is Required.',
  shortDescriptionRequired: 'Short Description Is Required.',
  shortDescriptionTooLong: 'Short Description Must Be 500 Characters Or Fewer.',
  circularNumberTooLong: 'Circular Number Must Be 50 Characters Or Fewer.',
  readOutInstructionTooLong: 'Read-Out Instruction Must Be 300 Characters Or Fewer.',
  contentTooLong: 'Content Must Be 100,000 Characters Or Fewer.',
  contentTextTooLong: 'Content Must Be 1,000 Characters Or Fewer.',
  circularNumberInvalid: 'Circular Number Can Hold Only Letters, Digits, Spaces And . - /',
  effectiveDateBeforeIssueDate: 'Effective Date Must Be On Or After Issue Date.',
  statusInvalid: 'Status Is Not Valid.',
  publishAtRequired: 'Publish At Is Required.',
  expiresAtBeforePublishAt: 'Expires At Must Be After Publish At.',
  circularFileInvalidType: 'Circular File Must Be A PDF File.',
  circularFileTooLarge: 'Circular File Must Be 10 MB Or Smaller.',
  attachmentInvalidType: 'Attachment Must Be A PDF, PNG Or JPEG File.',
  attachmentTooLarge: 'Attachment Must Be 10 MB Or Smaller.',
  fileNameTooLong: 'File Name Must Be 255 Characters Or Fewer.',
  tooManyAttachments: 'A Circular Holds At Most 10 Attachments.',
  circularFileRequiredToPublish: 'Upload The Circular File Before Publishing.',
} as const)

/**
 * The schema of the form of a parish circular: a preview of the API validators with the same texts. A parish circular is for its own parish and has no acknowledgment.
 * "Upload The Circular File Before Publishing." is previewed on Save by `circularPublishFileError` (the file is not a form value); "This Circular Number Is Already Used."
 * is checked by the server only. The dates are `yyyy-MM-dd`, so they compare as text.
 */
export const circularSchema = z
  .object({
    circularNumber: z.string().trim().max(CIRCULAR_FIELD_LIMITS.circularNumber, CIRCULAR_MESSAGES.circularNumberTooLong).regex(CIRCULAR_NUMBER_PATTERN, CIRCULAR_MESSAGES.circularNumberInvalid),
    title: z.string().trim().min(1, CIRCULAR_MESSAGES.titleRequired).max(CIRCULAR_FIELD_LIMITS.title, CIRCULAR_MESSAGES.titleTooLong),
    issueDate: z.string().min(1, CIRCULAR_MESSAGES.issueDateInvalid),
    issuedById: z.string().min(1, CIRCULAR_MESSAGES.issuedByRequired),
    categoryId: z.string().min(1, CIRCULAR_MESSAGES.categoryRequired),
    languageId: z.string(),
    shortDescription: z.string().trim().min(1, CIRCULAR_MESSAGES.shortDescriptionRequired).max(CIRCULAR_FIELD_LIMITS.shortDescription, CIRCULAR_MESSAGES.shortDescriptionTooLong),
    content: z.string().max(CIRCULAR_FIELD_LIMITS.content, CIRCULAR_MESSAGES.contentTooLong).refine((html) => richTextLength(html) <= CIRCULAR_FIELD_LIMITS.contentText, CIRCULAR_MESSAGES.contentTextTooLong),
    effectiveDate: z.string(),
    readOutInstruction: z.string().trim().max(CIRCULAR_FIELD_LIMITS.readOutInstruction, CIRCULAR_MESSAGES.readOutInstructionTooLong),
    supersedesId: z.string(),
    status: z.string().min(1, CIRCULAR_MESSAGES.statusInvalid),
    publishAt: z.string().min(1, CIRCULAR_MESSAGES.publishAtRequired),
    expiresAt: z.string(),
    isFeatured: z.boolean(),
    roleIds: z.array(z.string()),
  })
  .superRefine((v, ctx) => {
    if (v.issueDate !== '' && v.effectiveDate !== '' && v.effectiveDate < v.issueDate) ctx.addIssue({ code: 'custom', path: ['effectiveDate'], message: CIRCULAR_MESSAGES.effectiveDateBeforeIssueDate })
    if (v.publishAt !== '' && v.expiresAt !== '' && v.expiresAt <= v.publishAt) ctx.addIssue({ code: 'custom', path: ['expiresAt'], message: CIRCULAR_MESSAGES.expiresAtBeforePublishAt })
  })

/** The outcome of `validateCircularFiles`: the files that may be sent, and the first problem found (`undefined` when every chosen file was accepted). */
export interface CircularFilesCheck {
  accepted: File[]
  message: string | undefined
}

/** The extension of a file name in lower case (`circular.PDF` gives `pdf`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/**
 * The files of a kind (`CIRCULAR_FILE_KIND`) that may be sent for a circular that already holds `existing`: the circular file one PDF of at most 10 MB (a new one
 * replaces the stored one, so only the first valid file is kept), an attachment a PDF, PNG or JPEG of at most 10 MB and no more than the room left of 10. A file of the
 * wrong type or size is left out; past the room the rest is left out. The server checks the bytes and the count again.
 */
export const validateCircularFiles = (existing: CircularFile[], next: File[], kind: number): CircularFilesCheck => {
  const isCircularFile = kind === CIRCULAR_FILE_KIND.circularFile
  const rules = isCircularFile ? CIRCULAR_FILE_LIMITS.circularFile : CIRCULAR_FILE_LIMITS.attachment
  const room = isCircularFile ? rules.maxCount : Math.max(rules.maxCount - existing.filter((file) => file.kind === kind).length, 0)
  const valid: File[] = []
  let message: string | undefined
  for (const file of next) {
    if (!(rules.extensions as readonly string[]).includes(extensionOf(file.name))) message ??= isCircularFile ? CIRCULAR_MESSAGES.circularFileInvalidType : CIRCULAR_MESSAGES.attachmentInvalidType
    else if (file.name.length > CIRCULAR_FILE_NAME_MAX_LENGTH) message ??= CIRCULAR_MESSAGES.fileNameTooLong
    else if (file.size > megabytesToBytes(rules.maxSizeMb)) message ??= isCircularFile ? CIRCULAR_MESSAGES.circularFileTooLarge : CIRCULAR_MESSAGES.attachmentTooLarge
    else valid.push(file)
  }
  if (!isCircularFile && valid.length > room) message ??= CIRCULAR_MESSAGES.tooManyAttachments
  return { accepted: valid.slice(0, room), message }
}

/**
 * The publish rule of the server (`CircularSaveStatus.FileRequired`, "Upload The Circular File Before Publishing."): Published needs a circular file, stored or picked to
 * be uploaded by this save; `undefined` when the rule holds. A preview: the server stays authoritative.
 */
export const circularPublishFileError = (status: string, hasCircularFile: boolean): string | undefined =>
  (status === CIRCULAR_STATUS.published && !hasCircularFile ? CIRCULAR_MESSAGES.circularFileRequiredToPublish : undefined)
