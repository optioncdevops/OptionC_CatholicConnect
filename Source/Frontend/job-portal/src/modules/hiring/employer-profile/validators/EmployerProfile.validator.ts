import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The limits of `EmployerLimits` and `UploadLimits` (Job Portal API, `JobLimits.cs`); the API validator is authoritative. */
export const EMPLOYER_FIELD_LIMITS = Object.freeze({ about: 20000, website: 255, fileName: 150 } as const)

/** The logo rules of the API (JP-D21): a JPEG, PNG or WebP image of at most 2 MB (the API also checks the bytes). */
export const EMPLOYER_FILE_LIMITS = Object.freeze({ maxSizeMb: 2, extensions: ['jpg', 'jpeg', 'png', 'webp'] } as const)

/** The help text of the Logo section, built from `EMPLOYER_FILE_LIMITS` so a changed limit changes the text too (body text, sentence case). */
export const EMPLOYER_LOGO_HINT = `A JPEG, PNG or WebP image of at most ${String(EMPLOYER_FILE_LIMITS.maxSizeMb)} MB.`

/** The texts of the form and the logo rule: the texts of `JobPortalMessageCatalog`, copied exactly. */
export const EMPLOYER_MESSAGES = Object.freeze({
  aboutTooLong: 'About must be at most 20,000 characters including formatting.',
  websiteInvalid: 'Website must be an https address of at most 255 characters.',
  imageInvalid: 'The image must be a JPEG, PNG or WebP file of at most 2 MB.',
  fileNameTooLong: 'The file name must be at most 150 characters.',
} as const)

/** An absolute https address (the API checks the same with `Uri` and the https scheme). */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#][^\s]*$/i

/** The schema of the form: a preview of `EmployerDTOValidator` with the same texts. */
export const employerProfileSchema = z.object({
  about: z.string().max(EMPLOYER_FIELD_LIMITS.about, EMPLOYER_MESSAGES.aboutTooLong),
  website: z.string().trim().refine((value) => value === '' || (value.length <= EMPLOYER_FIELD_LIMITS.website && HTTPS_ADDRESS.test(value)), EMPLOYER_MESSAGES.websiteInvalid),
})

/** The extension of a file name in lower case (`logo.PNG` gives `png`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem of a chosen logo (type, size, name length), or `undefined` when it may be sent. The server checks the bytes again. */
export const validateEmployerLogo = (file: File): string | undefined => {
  if (!(EMPLOYER_FILE_LIMITS.extensions as readonly string[]).includes(extensionOf(file.name))) return EMPLOYER_MESSAGES.imageInvalid
  if (file.size === 0 || file.size > megabytesToBytes(EMPLOYER_FILE_LIMITS.maxSizeMb)) return EMPLOYER_MESSAGES.imageInvalid
  if (file.name.length > EMPLOYER_FIELD_LIMITS.fileName) return EMPLOYER_MESSAGES.fileNameTooLong
  return undefined
}
