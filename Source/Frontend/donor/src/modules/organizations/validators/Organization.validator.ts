import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** Column sizes of dbo.Organizations (`DonorLimits.cs`, the API's `OrganizationDTOValidator`); the API validator is authoritative. */
export const ORGANIZATION_FIELD_LIMITS = Object.freeze({
  organizationName: 250,
  address: 300,
  city: 100,
  zipCode: 10,
  phoneDigits: 10,
  email: 50,
  passwordMin: 8,
  passwordMax: 50,
} as const)

/** The logo the API accepts (`Organization/UploadLogo`: PNG, JPG or GIF, at most 1 MB; the server also checks the content). */
export const ORGANIZATION_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg', 'gif'] } as const)

/** The special characters a password must contain one of. */
export const ORGANIZATION_PASSWORD_SPECIALS = '!@#$%&'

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
  emailRequired: 'Email Is Required.',
  emailTooLong: `Email Must Be At Most ${String(ORGANIZATION_FIELD_LIMITS.email)} Characters.`,
  emailInvalid: 'Enter A Valid Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: `Password Must Be At Least ${String(ORGANIZATION_FIELD_LIMITS.passwordMin)} Characters.`,
  passwordTooLong: `Password Must Be At Most ${String(ORGANIZATION_FIELD_LIMITS.passwordMax)} Characters.`,
  passwordWeak: `Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of ${ORGANIZATION_PASSWORD_SPECIALS}.`,
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
  logoType: 'Upload A PNG, JPG Or GIF Image.',
  logoTooLarge: `Image Must Be At Most ${String(ORGANIZATION_FILE_LIMITS.maxSizeMb)} MB.`,
} as const)

/** The hint under the first Admin's password. */
export const ORGANIZATION_PASSWORD_HINT = `Use ${String(ORGANIZATION_FIELD_LIMITS.passwordMin)} to ${String(ORGANIZATION_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a number and one of ${ORGANIZATION_PASSWORD_SPECIALS}.`

const ZIP = /^\d{5}(-\d{4})?$/
const TEN_DIGITS = /^\d{10}$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[!@#$%&]/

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
      city: requiredText(ORGANIZATION_MESSAGES.cityRequired, ORGANIZATION_MESSAGES.cityTooLong, ORGANIZATION_FIELD_LIMITS.city),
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
      const email = values.email.trim()
      if (email === '') ctx.addIssue({ code: 'custom', path: ['email'], message: ORGANIZATION_MESSAGES.emailRequired })
      else if (email.length > ORGANIZATION_FIELD_LIMITS.email) ctx.addIssue({ code: 'custom', path: ['email'], message: ORGANIZATION_MESSAGES.emailTooLong })
      else if (!z.email().safeParse(email).success) ctx.addIssue({ code: 'custom', path: ['email'], message: ORGANIZATION_MESSAGES.emailInvalid })
      const { adminPassword, confirmPassword } = values
      if (adminPassword === '') ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordRequired })
      else if (adminPassword.length < ORGANIZATION_FIELD_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordTooShort })
      else if (adminPassword.length > ORGANIZATION_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordTooLong })
      else if (!(PASSWORD_UPPER.test(adminPassword) && PASSWORD_LOWER.test(adminPassword) && PASSWORD_DIGIT.test(adminPassword) && PASSWORD_SPECIAL.test(adminPassword))) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordWeak })
      if (confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: ORGANIZATION_MESSAGES.confirmPasswordRequired })
      else if (confirmPassword !== adminPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: ORGANIZATION_MESSAGES.confirmPasswordMismatch })
    })
