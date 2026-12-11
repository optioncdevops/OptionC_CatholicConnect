import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes of dbo.InstitutionDocument (`InstitutionDocumentLimits`, `InstitutionDocumentDTOValidator` of the Institution API); the API validator is authoritative. */
export const DOCUMENT_FIELD_LIMITS = Object.freeze({ title: 200, notes: 500, fileName: 255 } as const)

/** The file rules of the API: PDF, JPEG or PNG, at most 5 MB (the API checks the first bytes of the file as well). */
export const DOCUMENT_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['pdf', 'png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules (the same as `InstitutionDocumentMessages` of the API). */
export const DOCUMENT_MESSAGES = Object.freeze({
  documentTypeRequired: 'Document Type Is Required.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be At Most 200 Characters.',
  notesTooLong: 'Notes Must Be At Most 500 Characters.',
  validToBeforeDate: 'Expires On Must Not Be Before Issued On.',
  fileRequired: 'File Is Required.',
  fileTooLarge: 'File Must Be At Most 5 MB.',
  fileNameTooLong: 'File Name Must Be At Most 255 Characters.',
  fileInvalidType: 'File Must Be A PDF, JPEG Or PNG.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a document file (none, wrong type, name too long, larger than 5 MB), or `undefined` when it is acceptable. The upload control and the page use the same limits. */
export const validateDocumentFile = (file: File | undefined): string | undefined => {
  if (!file) return DOCUMENT_MESSAGES.fileRequired
  const allowed: readonly string[] = DOCUMENT_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return DOCUMENT_MESSAGES.fileInvalidType
  if (file.name.length > DOCUMENT_FIELD_LIMITS.fileName) return DOCUMENT_MESSAGES.fileNameTooLong
  if (file.size > megabytesToBytes(DOCUMENT_FILE_LIMITS.maxSizeMb)) return DOCUMENT_MESSAGES.fileTooLarge
  return undefined
}

/** The schema of the described fields: a preview of the API validator with the same texts. Whether the type is active is checked by the server. */
export const documentSchema = z
  .object({
    documentTypeId: z.string().min(1, DOCUMENT_MESSAGES.documentTypeRequired),
    title: z.string().trim().min(1, DOCUMENT_MESSAGES.titleRequired).max(DOCUMENT_FIELD_LIMITS.title, DOCUMENT_MESSAGES.titleTooLong),
    documentDate: z.string(),
    validTo: z.string(),
    notes: z.string().trim().max(DOCUMENT_FIELD_LIMITS.notes, DOCUMENT_MESSAGES.notesTooLong),
  })
  .superRefine((v, ctx) => {
    if (v.documentDate !== '' && v.validTo !== '' && v.validTo < v.documentDate) ctx.addIssue({ code: 'custom', path: ['validTo'], message: DOCUMENT_MESSAGES.validToBeforeDate })
  })
