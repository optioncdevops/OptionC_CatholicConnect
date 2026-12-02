import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { toPositiveInt } from '@app/utilities/valueConvert'

/*
 * Form rules of the add and edit organisation screens: a preview of the API validators (`OrganizationCreateDTOValidator`, `OrganizationUpdateDTOValidator`), which
 * are Donor's rules with Donor's texts, because the organisation and its first Admin live in the Donor and Event database and the Admin signs in to Donor. The server
 * stays authoritative: it also checks that no other organisation has the e-mail and that the state and country are in its lists.
 */

/** Column sizes of dbo.Organizations and Donor's password rule (`OrganizationLimits.cs` of ParishAcutis); the API validator is authoritative. */
export const ORGANIZATION_FIELD_LIMITS = Object.freeze({
  organizationName: 250,
  address: 300,
  city: 100,
  phoneDigits: 10,
  email: 50,
  passwordMin: 8,
  passwordMax: 50,
} as const)

/** The logo rules of the API (`OrganizationLogoDTOValidator`): PNG or JPEG, at most 1 MB (`OrganizationLimits.LogoMaxBytes`). */
export const ORGANIZATION_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/**
 * The size the upload control itself accepts (1 GB, a finite value: `megabytesToBytes` turns a non-finite one into 0). The control's own size check would drop a
 * larger file with its own text and let the form save without it, so the file is taken into the form and `validateOrganizationLogo` refuses it with the API's
 * message ("Logo Must Be 1 MB Or Smaller.") and blocks the save; nothing above `ORGANIZATION_FILE_LIMITS.maxSizeMb` is ever sent.
 */
export const ORGANIZATION_LOGO_PICK_MAX_MB = 1024

/** The hint under the logo control (the control would otherwise print its own accepted size). */
export const ORGANIZATION_LOGO_HINT = 'PNG, JPG, JPEG up to 1 MB'

/** The texts of the form rules: Donor's texts word for word (the API's `OrganizationMessages`), Title Case sentences that name the field. */
export const ORGANIZATION_MESSAGES = Object.freeze({
  nameRequired: 'Organization Name Is Required.',
  nameTooLong: 'Organization Name Must Be At Most 250 Characters.',
  addressRequired: 'Address Is Required.',
  addressTooLong: 'Address Must Be At Most 300 Characters.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be At Most 100 Characters.',
  cityNoDigits: 'City Cannot Contain Numbers.',
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Zip Code Must Be 5 Digits Or In The Format Of Zip+4.',
  countryRequired: 'Country Is Required.',
  phoneRequired: 'Phone Number Is Required.',
  phoneInvalid: 'Phone Number Must Be 10 Digits.',
  faxRequired: 'Fax Is Required.',
  faxInvalid: 'Fax Must Be 10 Digits.',
  startDateRequired: 'Start Date Is Required.',
  startDateBeforeToday: 'Start Date Cannot Be Before Today.',
  endDateRequired: 'End Date Is Required.',
  endDateBeforeStart: 'End Date Cannot Be Less Than Start Date.',
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Must Be At Most 50 Characters.',
  emailInvalid: 'Enter A Valid Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: 'Password Must Be At Least 8 Characters.',
  passwordTooLong: 'Password Must Be At Most 50 Characters.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of !@#$%&.',
  confirmRequired: 'Confirm Password Is Required.',
  confirmMismatch: 'Password And Confirm Password Do Not Match.',
  logoType: 'Logo Must Be A PNG Or JPEG Image.',
  logoSize: 'Logo Must Be 1 MB Or Smaller.',
  logoCount: 'Only One Logo Can Be Uploaded.',
} as const)

/** The hint under the password field: Donor's rule. */
export const ORGANIZATION_PASSWORD_HINT = '8 to 50 characters with an upper-case letter, a lower-case letter, a number and one of !@#$%&.'

const ZIP = /^\d{5}(-\d{4})?$/
const DIGITS = /\D/g
const NO_DIGIT = /^[^0-9]*$/
const EMAIL = /^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$/
const PASSWORD = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[!@#$%&]).+$/

const digitCount = (value: string): number => value.replace(DIGITS, '').length

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a logo file (wrong type, or larger than the limit), or `undefined` when it is acceptable; the API also checks the content. */
export const validateOrganizationLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = ORGANIZATION_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return ORGANIZATION_MESSAGES.logoType
  if (file.size > megabytesToBytes(ORGANIZATION_FILE_LIMITS.maxSizeMb)) return ORGANIZATION_MESSAGES.logoSize
  return undefined
}
const requiredText = (required: string, max: number, tooLong: string) => z.string().trim().min(1, required).max(max, tooLong)

/**
 * The schema of the organisation form. `isNew` adds the e-mail (the first Admin's sign-in), the first Admin's password and its confirmation, and the rule that the
 * start date is not before `today` (`yyyy-MM-dd`), as the API does on an add; on an edit the e-mail is shown read only and no password is asked.
 */
export const organizationSchema = (isNew: boolean, today: string) =>
  z
    .object({
      organizationName: requiredText(ORGANIZATION_MESSAGES.nameRequired, ORGANIZATION_FIELD_LIMITS.organizationName, ORGANIZATION_MESSAGES.nameTooLong),
      address: requiredText(ORGANIZATION_MESSAGES.addressRequired, ORGANIZATION_FIELD_LIMITS.address, ORGANIZATION_MESSAGES.addressTooLong),
      city: requiredText(ORGANIZATION_MESSAGES.cityRequired, ORGANIZATION_FIELD_LIMITS.city, ORGANIZATION_MESSAGES.cityTooLong).regex(NO_DIGIT, ORGANIZATION_MESSAGES.cityNoDigits),
      state: z.string().min(1, ORGANIZATION_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, ORGANIZATION_MESSAGES.zipRequired).regex(ZIP, ORGANIZATION_MESSAGES.zipInvalid),
      country: z.string().min(1, ORGANIZATION_MESSAGES.countryRequired),
      phoneNumber: z.string().min(1, ORGANIZATION_MESSAGES.phoneRequired).refine((value) => digitCount(value) === ORGANIZATION_FIELD_LIMITS.phoneDigits, ORGANIZATION_MESSAGES.phoneInvalid),
      fax: z.string().min(1, ORGANIZATION_MESSAGES.faxRequired).refine((value) => digitCount(value) === ORGANIZATION_FIELD_LIMITS.phoneDigits, ORGANIZATION_MESSAGES.faxInvalid),
      email: z.string(),
      isDmsAccess: z.boolean(),
      isEventAccess: z.boolean(),
      dmsStartDate: z.string().min(1, ORGANIZATION_MESSAGES.startDateRequired),
      dmsEndDate: z.string().min(1, ORGANIZATION_MESSAGES.endDateRequired),
      adminPassword: z.string(),
      confirmPassword: z.string(),
      logo: z.array(z.instanceof(File)),
      removeLogo: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (v.logo.length > 1) ctx.addIssue({ code: 'custom', path: ['logo'], message: ORGANIZATION_MESSAGES.logoCount })
      const logoProblem = v.logo[0] ? validateOrganizationLogo(v.logo[0]) : undefined
      if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
      if (v.dmsStartDate !== '' && v.dmsEndDate !== '' && v.dmsEndDate < v.dmsStartDate) ctx.addIssue({ code: 'custom', path: ['dmsEndDate'], message: ORGANIZATION_MESSAGES.endDateBeforeStart })
      if (!isNew) return
      if (v.dmsStartDate !== '' && v.dmsStartDate < today) ctx.addIssue({ code: 'custom', path: ['dmsStartDate'], message: ORGANIZATION_MESSAGES.startDateBeforeToday })
      const email = v.email.trim()
      if (email === '') ctx.addIssue({ code: 'custom', path: ['email'], message: ORGANIZATION_MESSAGES.emailRequired })
      else if (email.length > ORGANIZATION_FIELD_LIMITS.email) ctx.addIssue({ code: 'custom', path: ['email'], message: ORGANIZATION_MESSAGES.emailTooLong })
      else if (!EMAIL.test(email)) ctx.addIssue({ code: 'custom', path: ['email'], message: ORGANIZATION_MESSAGES.emailInvalid })
      if (v.adminPassword === '') ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordRequired })
      else if (v.adminPassword.length < ORGANIZATION_FIELD_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordTooShort })
      else if (v.adminPassword.length > ORGANIZATION_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordTooLong })
      else if (!PASSWORD.test(v.adminPassword)) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: ORGANIZATION_MESSAGES.passwordWeak })
      if (v.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: ORGANIZATION_MESSAGES.confirmRequired })
      else if (v.confirmPassword !== v.adminPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: ORGANIZATION_MESSAGES.confirmMismatch })
    })

/** Limits of the Payment Settings tab: `OrganizationPaymentLimits.cs` of ParishAcutis (@OrgKey nvarchar(200); MattMoney's AppKey max 64). The API validator is authoritative. */
export const ORGANIZATION_PAYMENT_LIMITS = Object.freeze({ orgKey: 200, appKey: 64 } as const)

/** The texts of the Payment Settings tab: the API's own texts (`OrganizationMessages`), and the hints under the key fields. */
export const ORGANIZATION_PAYMENT_MESSAGES = Object.freeze({
  providerOrganizationRequired: 'MattMoney Organization Id Is Required.',
  orgKeyTooLong: `Organization Key Must Be At Most ${String(ORGANIZATION_PAYMENT_LIMITS.orgKey)} Characters.`,
  appKeyTooLong: `Application Key Must Be At Most ${String(ORGANIZATION_PAYMENT_LIMITS.appKey)} Characters.`,
  /** The hint under a key field when one is stored (the key itself is never shown). */
  keySaved: 'A key is saved. Leave empty to keep it.',
  keyMissing: 'No key is saved yet.',
} as const)

/** The schema of the Payment Settings tab: a MattMoney Organization Id above 0; the keys optional (empty keeps the stored one) within their lengths. */
export const organizationPaymentSchema = z.object({
  providerOrganizationId: z.string().refine((value) => toPositiveInt(value) !== undefined, ORGANIZATION_PAYMENT_MESSAGES.providerOrganizationRequired),
  orgKey: z.string().max(ORGANIZATION_PAYMENT_LIMITS.orgKey, ORGANIZATION_PAYMENT_MESSAGES.orgKeyTooLong),
  appKey: z.string().max(ORGANIZATION_PAYMENT_LIMITS.appKey, ORGANIZATION_PAYMENT_MESSAGES.appKeyTooLong),
  isCardEnabled: z.boolean(),
  isAchEnabled: z.boolean(),
})
