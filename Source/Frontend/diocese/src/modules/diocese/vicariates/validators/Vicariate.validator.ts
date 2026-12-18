import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the vicariate screens: a preview of the API validators (`VicariateDTOValidator`, `VicariateUpdateDTOValidator`) with the
 * same limits (the dbo.Vicariate column sizes) and the legacy mobile mask (999) 999-9999. Whether the Id is required depends on the diocese
 * setting, which the server decides (it answers "Id Is Required." when the diocese types its ids), so the form only limits its length.
 */

/** Column sizes of dbo.Vicariate; the mobile mask `(999) 999-9999` is 14 characters. */
export const VICARIATE_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, mobile: 14, landline: 20, email: 50 } as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const VICARIATE_MESSAGES = Object.freeze({
  codeTooLong: 'Id Is Too Long.',
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Is Too Long.',
  vicarRequired: 'Vicar General Is Required.',
  startedOnRequired: 'Start Date Is Required.',
  startedOnFuture: 'Start Date Cannot Be In The Future.',
  establishedOnRequired: 'Establishment Date Is Required.',
  establishedOnFuture: 'Establishment Date Cannot Be In The Future.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  landlineTooLong: 'Phone (Landline) Is Too Long.',
  landlineInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
} as const)

const MOBILE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/** The schema of the vicariate form (every field is text; `toInput` of the module turns it into the API body). */
export const vicariateSchema = z.object({
  code: z.string().trim().max(VICARIATE_FIELD_LIMITS.code, VICARIATE_MESSAGES.codeTooLong),
  name: z.string().trim().min(1, VICARIATE_MESSAGES.nameRequired).max(VICARIATE_FIELD_LIMITS.name, VICARIATE_MESSAGES.nameTooLong),
  vicarId: z.string().min(1, VICARIATE_MESSAGES.vicarRequired),
  startedOn: z.string().min(1, VICARIATE_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), VICARIATE_MESSAGES.startedOnFuture),
  establishedOn: z.string().min(1, VICARIATE_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), VICARIATE_MESSAGES.establishedOnFuture),
  mobile: z.string().trim().min(1, VICARIATE_MESSAGES.mobileRequired).regex(MOBILE_PATTERN, VICARIATE_MESSAGES.mobileInvalid),
  landline: z.string().trim().max(VICARIATE_FIELD_LIMITS.landline, VICARIATE_MESSAGES.landlineTooLong).refine((value) => value === '' || MOBILE_PATTERN.test(value), VICARIATE_MESSAGES.landlineInvalid),
  email: z.string().trim().min(1, VICARIATE_MESSAGES.emailRequired).max(VICARIATE_FIELD_LIMITS.email, VICARIATE_MESSAGES.emailInvalid).pipe(z.email(VICARIATE_MESSAGES.emailInvalid)),
  notes: z.string(),
})

/** The import file rules of the API (`VicariateImportLimits`): one Excel workbook (.xlsx) of at most 2 MB and 1,000 rows. */
export const VICARIATE_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 1000, extensions: ['xlsx'] } as const)

/** The texts of the import file check: Title Case sentences that name the field. */
export const VICARIATE_IMPORT_MESSAGES = Object.freeze({
  fileRequired: 'File Is Required.',
  fileEmpty: 'File Is Empty.',
  fileType: 'File Must Be An Excel Workbook (.xlsx).',
  fileSize: 'File Must Be At Most 2 MB.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with the chosen import file (none chosen, empty, wrong type, larger than the limit), or `undefined` when it is acceptable. The upload step uses it before the post. */
export const validateVicariateImportFile = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = VICARIATE_IMPORT_LIMITS.extensions
  if (!file) return VICARIATE_IMPORT_MESSAGES.fileRequired
  if (!allowed.includes(extensionOf(file.name))) return VICARIATE_IMPORT_MESSAGES.fileType
  if (file.size === 0) return VICARIATE_IMPORT_MESSAGES.fileEmpty
  if (file.size > megabytesToBytes(VICARIATE_IMPORT_LIMITS.maxSizeMb)) return VICARIATE_IMPORT_MESSAGES.fileSize
  return undefined
}