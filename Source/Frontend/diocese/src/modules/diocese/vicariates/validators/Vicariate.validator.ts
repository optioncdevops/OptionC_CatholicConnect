import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { containsHtmlTag, isCodeText, isUsPhoneNumber } from '@app/utilities/textRules'
import { LANDLINE_CODE_PATTERN, landlineError } from '../../diocese/validators/Diocese.validator'
import { landlineText } from '../../diocese/utils/landlineStorage'

/*
 * Form rules of the vicariate screens: a preview of the API validators (`VicariateDTOValidator`, `VicariateUpdateDTOValidator`) with the
 * same limits (the dbo.Vicariate column sizes) and the legacy mobile mask (999) 999-9999. Whether the Id is required depends on the diocese
 * setting, which the server decides (it answers "Id Is Required." when the diocese types its ids), so the form only limits its length.
 */

/** Column sizes of dbo.Vicariate; the mobile mask `(999) 999-9999` is 14 characters. */
export const VICARIATE_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, mobile: 14, landline: 20, email: 50,
  /** The most text characters of the notes editor (tags not counted). The column holds more, so this is a limit of the form only (as the diocese profile's notes). */
  notes: 500 } as const)

/** The texts of the form rules: sentence-case sentences that name the field. The landline texts are the diocese profile's (the same rule). */
export const VICARIATE_MESSAGES = Object.freeze({
  codeRequired: 'Deanery id is required.',
  vicarRequired: 'Vicar forane is required.',
  codeTooLong: 'Deanery id is too long.',
  codeInvalid: 'Deanery id must start with a letter or digit and contain only letters, digits, periods, underscores and hyphens.',
  nameRequired: 'Deanery name is required.',
  nameTooLong: 'Deanery name is too long.',
  nameHtml: 'Deanery name must not contain HTML tags.',
  startedOnRequired: 'Start date is required.',
  startedOnFuture: 'Start date cannot be in the future.',
  establishedOnRequired: 'Establishment date is required.',
  establishedOnFuture: 'Establishment date cannot be in the future.',
  mobileRequired: 'Mobile number is required.',
  mobileInvalid: 'Enter a valid mobile number, for example (202) 555-0123.',
  landlineTooLong: 'Phone (landline) is too long.',
  emailRequired: 'Email is required.',
  emailInvalid: 'Enter a valid email address.',
} as const)

const MOBILE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/**
 * The schema of the vicariate form (every field is text; `toInput` of the module turns it into the API body). The Id is required when the form
 * shows it for typing (`codeRequired`: an add on a diocese that types its ids); the landline follows the diocese profile rules (country code,
 * United States numbers as (999) 999-9999, other numbers 4 to 14 digits); every rule runs while the user types.
 */
export const vicariateSchema = (codeRequired: boolean) => z.object({
  code: codeRequired
    ? z.string().trim().min(1, VICARIATE_MESSAGES.codeRequired).max(VICARIATE_FIELD_LIMITS.code, VICARIATE_MESSAGES.codeTooLong).refine(isCodeText, VICARIATE_MESSAGES.codeInvalid)
    : z.string().trim().max(VICARIATE_FIELD_LIMITS.code, VICARIATE_MESSAGES.codeTooLong).refine(isCodeText, VICARIATE_MESSAGES.codeInvalid),
  name: z.string().trim().min(1, VICARIATE_MESSAGES.nameRequired).max(VICARIATE_FIELD_LIMITS.name, VICARIATE_MESSAGES.nameTooLong).refine((value) => !containsHtmlTag(value), VICARIATE_MESSAGES.nameHtml),
  vicarId: z.string().min(1, VICARIATE_MESSAGES.vicarRequired),
  startedOn: z.string().min(1, VICARIATE_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), VICARIATE_MESSAGES.startedOnFuture),
  establishedOn: z.string().min(1, VICARIATE_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), VICARIATE_MESSAGES.establishedOnFuture),
  mobile: z.string().trim().min(1, VICARIATE_MESSAGES.mobileRequired).regex(MOBILE_PATTERN, VICARIATE_MESSAGES.mobileInvalid).refine(isUsPhoneNumber, VICARIATE_MESSAGES.mobileInvalid),
  landlineCountryCode: z.string(),
  landline: z.string().trim(),
  email: z.string().trim().min(1, VICARIATE_MESSAGES.emailRequired).max(VICARIATE_FIELD_LIMITS.email, VICARIATE_MESSAGES.emailInvalid).pipe(z.email(VICARIATE_MESSAGES.emailInvalid)),
  notes: z.string(),
}).superRefine((v, ctx) => {
  const message = landlineError(v.landlineCountryCode, v.landline)
  if (message !== '') ctx.addIssue({ code: 'custom', path: [LANDLINE_CODE_PATTERN.test(v.landlineCountryCode) ? 'landline' : 'landlineCountryCode'], message })
  else if (landlineText(v.landlineCountryCode, v.landline).length > VICARIATE_FIELD_LIMITS.landline) ctx.addIssue({ code: 'custom', path: ['landline'], message: VICARIATE_MESSAGES.landlineTooLong })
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