import { z } from 'zod'
import { EMAIL_MAX_LENGTH, emailProblem } from '@app/utilities/email'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { NAME_RULE_MESSAGES, hasNoDigits } from '@app/utilities/nameRule'
import { PASSWORD_LIMITS, confirmPasswordProblem, passwordProblem } from '@app/utilities/passwordRule'

/** Column sizes of dbo.Organizations (`DonorLimits.cs`, the API's `OrganizationDTOValidator`); the API validator is authoritative. */
export const ORGANIZATION_FIELD_LIMITS = Object.freeze({
  organizationName: 250,
  address: 300,
  city: 100,
  zipCode: 10,
  phoneDigits: 10,
  email: EMAIL_MAX_LENGTH,
  passwordMax: PASSWORD_LIMITS.max,
} as const)

/** The logo the API accepts (`Organization/UploadLogo`: PNG, JPG or GIF, at most 1 MB; the server also checks the content). */
export const ORGANIZATION_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg', 'gif'] } as const)

/** The texts of the forms: the API's own texts, Title Case sentences that name the field. */
export const ORGANIZATION_MESSAGES = Object.freeze({
  nameRequired: 'Organization Name Is Required.',
  nameTooLong: `Organization Name Must Be At Most ${String(ORGANIZATION_FIELD_LIMITS.organizationName)} Characters.`,
  addressRequired: 'Address Is Required.',
  addressTooLong: `Address Must Be At Most ${String(ORGANIZATION_FIELD_LIMITS.address)} Characters.`,
  cityRequired: 'City Is Required.',
  cityTooLong: `City Must Be At Most ${String(ORGANIZATION_FIELD_LIMITS.city)} Characters.`,
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Zip Code Must Be 5 Digits Or In The Format Of Zip+4.',
  countryRequired: 'Country Is Required.',
  phoneRequired: 'Phone Number Is Required.',
  phoneInvalid: `Phone Number Must Be ${String(ORGANIZATION_FIELD_LIMITS.phoneDigits)} Digits.`,
  faxRequired: 'Fax Is Required.',
  faxInvalid: `Fax Must Be ${String(ORGANIZATION_FIELD_LIMITS.phoneDigits)} Digits.`,
  startDateRequired: 'Start Date Is Required.',
  startDateBeforeToday: 'Start Date Cannot Be Before Today.',
  endDateRequired: 'End Date Is Required.',
  endDateBeforeStart: 'End Date Cannot Be Less Than Start Date.',
  logoType: 'Upload A PNG, JPG Or GIF Image.',
  logoTooLarge: `Image Must Be At Most ${String(ORGANIZATION_FILE_LIMITS.maxSizeMb)} MB.`,
} as const)

const ZIP = /^\d{5}(-\d{4})?$/
const TEN_DIGITS = /^\d{10}$/

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen logo (its type or its size), or `undefined` when the file is acceptable. */
export const validateOrganizationLogo = (file: File): string | undefined => {
  if (!ORGANIZATION_FILE_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return ORGANIZATION_MESSAGES.logoType
  if (file.size > megabytesToBytes(ORGANIZATION_FILE_LIMITS.maxSizeMb)) return ORGANIZATION_MESSAGES.logoTooLarge
  return undefined
}

const requiredText = (required: string, tooLong: string, max: number) => z.string().trim().min(1, required).max(max, tooLong)

/**
 * The schema of the organisation form, a preview of the API validator with the same texts. `isNew` adds the e-mail (the first Admin's
 * sign-in), the first Admin's password and the rule that the start date is not before `today` (`yyyy-MM-dd`), as the API does on a create.
 * The server stays authoritative (it also checks the e-mail is not another organisation's, and the state and country against its lists).
 */
export const organizationSchema = (isNew: boolean, today: string) =>
  z
    .object({
      organizationName: requiredText(ORGANIZATION_MESSAGES.nameRequired, ORGANIZATION_MESSAGES.nameTooLong, ORGANIZATION_FIELD_LIMITS.organizationName),
      address: requiredText(ORGANIZATION_MESSAGES.addressRequired, ORGANIZATION_MESSAGES.addressTooLong, ORGANIZATION_FIELD_LIMITS.address),
      city: requiredText(ORGANIZATION_MESSAGES.cityRequired, ORGANIZATION_MESSAGES.cityTooLong, ORGANIZATION_FIELD_LIMITS.city).refine(hasNoDigits, NAME_RULE_MESSAGES.city),
      state: z.string().min(1, ORGANIZATION_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, ORGANIZATION_MESSAGES.zipRequired).regex(ZIP, ORGANIZATION_MESSAGES.zipInvalid),
      country: z.string().min(1, ORGANIZATION_MESSAGES.countryRequired),
      phoneNumber: z.string().min(1, ORGANIZATION_MESSAGES.phoneRequired).regex(TEN_DIGITS, ORGANIZATION_MESSAGES.phoneInvalid),
      fax: z.string().min(1, ORGANIZATION_MESSAGES.faxRequired).regex(TEN_DIGITS, ORGANIZATION_MESSAGES.faxInvalid),
      email: z.string(),
      isDmsAccess: z.boolean(),
      isEventAccess: z.boolean(),
      dmsStartDate: z.string().min(1, ORGANIZATION_MESSAGES.startDateRequired),
      dmsEndDate: z.string().min(1, ORGANIZATION_MESSAGES.endDateRequired),
      adminPassword: z.string(),
      confirmPassword: z.string(),
      logo: z.array(z.instanceof(File)).max(1),
    })
    .superRefine((values, ctx) => {
      if (values.dmsStartDate !== '' && values.dmsEndDate !== '' && values.dmsEndDate < values.dmsStartDate) ctx.addIssue({ code: 'custom', path: ['dmsEndDate'], message: ORGANIZATION_MESSAGES.endDateBeforeStart })
      const logoProblem = values.logo.map(validateOrganizationLogo).find((problem) => problem !== undefined)
      if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
      if (!isNew) return
      if (values.dmsStartDate !== '' && values.dmsStartDate < today) ctx.addIssue({ code: 'custom', path: ['dmsStartDate'], message: ORGANIZATION_MESSAGES.startDateBeforeToday })
      const emailIssue = emailProblem(values.email)
      if (emailIssue) ctx.addIssue({ code: 'custom', path: ['email'], message: emailIssue })
      const passwordIssue = passwordProblem(values.adminPassword)
      if (passwordIssue) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: passwordIssue })
      const confirmIssue = confirmPasswordProblem(values.confirmPassword, values.adminPassword)
      if (confirmIssue) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: confirmIssue })
    })
