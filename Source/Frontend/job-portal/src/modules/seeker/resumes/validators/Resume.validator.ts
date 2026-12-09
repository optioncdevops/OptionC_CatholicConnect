import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The limits of the résumé library (phase JP3 decision D3-7, the `JobPortal.Resume` columns); the API validator and the SQL procedure are authoritative. */
export const RESUME_FIELD_LIMITS = Object.freeze({ name: 100, countMax: 5 } as const)

/** The file rule of the API (JP-D21; the API also checks the first bytes): a PDF, DOC or DOCX of at most 5 MB. */
export const RESUME_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['pdf', 'doc', 'docx'] } as const)

/** The texts of the résumé forms: the texts the API sends for the same rules (sentence case, backend rule 0.27). */
export const RESUME_MESSAGES = Object.freeze({
  fileRequired: 'Choose a file to upload.',
  fileInvalid: `The résumé must be a PDF, DOC or DOCX file of at most ${String(RESUME_FILE_LIMITS.maxSizeMb)} MB.`,
  nameRequired: `Name is required and must be at most ${String(RESUME_FIELD_LIMITS.name)} characters.`,
  nameTooLong: `Name must be at most ${String(RESUME_FIELD_LIMITS.name)} characters.`,
} as const)

/** The help texts of the résumé page that state a limit (body text, sentence case). */
export const RESUME_HINTS = Object.freeze({
  library: `Keep up to ${String(RESUME_FIELD_LIMITS.countMax)} résumés; the default one is offered first when you apply.`,
  file: `A PDF, DOC or DOCX file of at most ${String(RESUME_FILE_LIMITS.maxSizeMb)} MB.`,
  name: 'Leave empty to use the file name.',
  full: `You already have ${String(RESUME_FIELD_LIMITS.countMax)} résumés. Delete one to upload another.`,
} as const)

/** The extension of a file name in lower case (`CV.PDF` gives `pdf`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem of a chosen résumé file (type and size, a preview only: the server checks the bytes), or `undefined` when it may be sent. */
export const validateResumeFile = (file: File): string | undefined => {
  if (!(RESUME_FILE_LIMITS.extensions as readonly string[]).includes(extensionOf(file.name))) return RESUME_MESSAGES.fileInvalid
  if (file.size === 0 || file.size > megabytesToBytes(RESUME_FILE_LIMITS.maxSizeMb)) return RESUME_MESSAGES.fileInvalid
  return undefined
}

/** The Upload dialog: one valid file, the name optional and capped. */
export const resumeUploadSchema = z
  .object({
    files: z.array(z.instanceof(File)),
    name: z.string().trim().max(RESUME_FIELD_LIMITS.name, RESUME_MESSAGES.nameTooLong),
  })
  .superRefine((v, ctx) => {
    const [file] = v.files
    const problem = file ? validateResumeFile(file) : RESUME_MESSAGES.fileRequired
    if (problem) ctx.addIssue({ code: 'custom', path: ['files'], message: problem })
  })

/** The Rename dialog: a name of 1 to 100 characters. */
export const resumeRenameSchema = z.object({
  name: z.string().trim().min(1, RESUME_MESSAGES.nameRequired).max(RESUME_FIELD_LIMITS.name, RESUME_MESSAGES.nameRequired),
})
