import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the add and edit diocese screens: a preview of the API validators (`DioceseDTOValidator`, with the limits of the
 * dbo.Diocese and dbo.UserDetails columns) that shows the same texts, so a refused form reads the same before and after the call. The
 * server stays authoritative: it also checks that the code, the name and the administrator e-mail are free, the country is active and
 * the state belongs to it, and it checks the logo by its content.
 */

/** The filter limits of the Diocese Report: the search length of the Report API validator (`DioceseListReportQueryDTOValidator`, Paging.MaxSearchLength). */
export const DIOCESE_REPORT_LIMITS = Object.freeze({ search: 100 } as const)

/** Column sizes of dbo.Diocese and dbo.UserDetails, the phone and fax rules and the password rules of the API validator. */
export const DIOCESE_FIELD_LIMITS = Object.freeze({
  code: 20,
  name: 250,
  motto: 50,
  address: 255,
  city: 50,
  zip: 10,
  email: 255,
  phone: 20,
  phoneMinDigits: 10,
  fax: 15,
  website: 255,
  adminName: 100,
  passwordMin: 8,
  passwordMax: 40,
} as const)

/** The logo rules of the API (`DioceseDTOValidator`): PNG or JPEG, at most 1 MB. */
export const DIOCESE_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const DIOCESE_UNITED_STATES_ID = '1'

/** The zip code of the United States: 5 digits, or ZIP+4. */
export const DIOCESE_US_ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** The values of the administrator's gender (0 male, 1 female). */
const GENDER_VALUES: readonly string[] = ['0', '1']
const PHONE_PATTERN = /^[0-9+().\s-]+$/
const FAX_PATTERN = /^\d+$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/
const NON_DIGITS = /\D/g

/** The texts of the form rules: Title Case sentences that name the field (the same words as the API validator). */
export const DIOCESE_MESSAGES = Object.freeze({
  codeRequired: 'Diocese Code Is Required.',
  codeTooLong: 'Diocese Code Is Too Long.',
  nameRequired: 'Diocese Name Is Required.',
  nameTooLong: 'Diocese Name Is Too Long.',
  mottoTooLong: 'Motto Is Too Long.',
  startedOnRequired: 'Start Date Is Required.',
  startedOnFuture: 'Start Date Cannot Be In The Future.',
  establishedOnRequired: 'Establishment Date Is Required.',
  establishedOnFuture: 'Establishment Date Cannot Be In The Future.',
  establishedOnBeforeStart: 'Establishment Date Must Be On Or After The Start Date.',
  addressLine1Required: 'Address Line 1 Is Required.',
  addressLine1TooLong: 'Address Line 1 Is Too Long.',
  addressLine2TooLong: 'Address Line 2 Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Is Too Long.',
  zipUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  emailRequired: 'Diocese Email Is Required.',
  emailTooLong: 'Diocese Email Is Too Long.',
  emailInvalid: 'Enter A Valid Diocese Email Address.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Valid Mobile Number With At Least 10 Digits.',
  phoneInvalid: 'Enter A Valid Phone Number With At Least 10 Digits.',
  faxInvalid: 'Fax Must Contain Digits Only And At Most 15 Characters.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
  adminFirstNameRequired: 'First Name Is Required.',
  adminFirstNameTooLong: 'First Name Is Too Long.',
  adminLastNameRequired: 'Last Name Is Required.',
  adminLastNameTooLong: 'Last Name Is Too Long.',
  adminGenderRequired: 'Gender Is Required.',
  adminEmailRequired: 'Email Is Required.',
  adminEmailTooLong: 'Email Is Too Long.',
  adminEmailInvalid: 'Enter A Valid Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: 'Password Must Be At Least 8 Characters.',
  passwordTooLong: 'Password Is Too Long.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  passwordMismatch: 'Password And Confirm Password Do Not Match.',
  logoType: 'Logo Must Be A PNG Or JPEG Image.',
  logoSize: 'Logo Must Be At Most 1 MB.',
  logoCount: 'Only One Logo Can Be Uploaded.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a logo file (wrong type, or larger than the limit), or `undefined` when it is acceptable. The upload control and the form use the same limits. */
export const validateDioceseLogo = (file: File): string | undefined => {
  const allowed: readonly string[] = DIOCESE_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return DIOCESE_MESSAGES.logoType
  if (file.size > megabytesToBytes(DIOCESE_FILE_LIMITS.maxSizeMb)) return DIOCESE_MESSAGES.logoSize
  return undefined
}

const phoneDigits = (value: string): number => value.replace(NON_DIGITS, '').length
const isValidPhone = (value: string): boolean => value.length <= DIOCESE_FIELD_LIMITS.phone && PHONE_PATTERN.test(value) && phoneDigits(value) >= DIOCESE_FIELD_LIMITS.phoneMinDigits

const requiredText = (required: string, max: number, tooLong: string) => z.string().trim().min(1, required).max(max, tooLong)
const optionalText = (max: number, tooLong: string) => z.string().trim().max(max, tooLong)

const isHttpUrl = (value: string): boolean => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

/**
 * The schema of the form. `passwordRequired` is true on an add and on the edit of a diocese that has no administrator account yet (the
 * API refuses it without a password); otherwise the password is optional and checked only when typed. `statesRequired` says whether a
 * country has states (`GetDioceseOptions` -> `hasStates`), which makes the State required.
 */
export const dioceseSchema = (passwordRequired: boolean, statesRequired: (countryId: string) => boolean) =>
  z
    .object({
      code: requiredText(DIOCESE_MESSAGES.codeRequired, DIOCESE_FIELD_LIMITS.code, DIOCESE_MESSAGES.codeTooLong),
      name: requiredText(DIOCESE_MESSAGES.nameRequired, DIOCESE_FIELD_LIMITS.name, DIOCESE_MESSAGES.nameTooLong),
      motto: optionalText(DIOCESE_FIELD_LIMITS.motto, DIOCESE_MESSAGES.mottoTooLong),
      startedOn: z.string().min(1, DIOCESE_MESSAGES.startedOnRequired),
      establishedOn: z.string().min(1, DIOCESE_MESSAGES.establishedOnRequired),
      addressLine1: requiredText(DIOCESE_MESSAGES.addressLine1Required, DIOCESE_FIELD_LIMITS.address, DIOCESE_MESSAGES.addressLine1TooLong),
      addressLine2: optionalText(DIOCESE_FIELD_LIMITS.address, DIOCESE_MESSAGES.addressLine2TooLong),
      city: requiredText(DIOCESE_MESSAGES.cityRequired, DIOCESE_FIELD_LIMITS.city, DIOCESE_MESSAGES.cityTooLong),
      countryId: z.string().min(1, DIOCESE_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: requiredText(DIOCESE_MESSAGES.zipRequired, DIOCESE_FIELD_LIMITS.zip, DIOCESE_MESSAGES.zipTooLong),
      email: z.string().trim().min(1, DIOCESE_MESSAGES.emailRequired).max(DIOCESE_FIELD_LIMITS.email, DIOCESE_MESSAGES.emailTooLong).pipe(z.email(DIOCESE_MESSAGES.emailInvalid)),
      mobile: z.string().trim().min(1, DIOCESE_MESSAGES.mobileRequired).refine(isValidPhone, DIOCESE_MESSAGES.mobileInvalid),
      phone: z.string().trim().refine((value) => value === '' || isValidPhone(value), DIOCESE_MESSAGES.phoneInvalid),
      fax: z.string().trim().refine((value) => value === '' || (value.length <= DIOCESE_FIELD_LIMITS.fax && FAX_PATTERN.test(value)), DIOCESE_MESSAGES.faxInvalid),
      website: z.string().trim().refine((value) => value === '' || (value.length <= DIOCESE_FIELD_LIMITS.website && isHttpUrl(value)), DIOCESE_MESSAGES.websiteInvalid),
      isClosed: z.boolean(),
      adminFirstName: requiredText(DIOCESE_MESSAGES.adminFirstNameRequired, DIOCESE_FIELD_LIMITS.adminName, DIOCESE_MESSAGES.adminFirstNameTooLong),
      adminLastName: requiredText(DIOCESE_MESSAGES.adminLastNameRequired, DIOCESE_FIELD_LIMITS.adminName, DIOCESE_MESSAGES.adminLastNameTooLong),
      adminGender: z.string().refine((value) => GENDER_VALUES.includes(value), DIOCESE_MESSAGES.adminGenderRequired),
      adminEmail: z.string().trim().min(1, DIOCESE_MESSAGES.adminEmailRequired).max(DIOCESE_FIELD_LIMITS.email, DIOCESE_MESSAGES.adminEmailTooLong).pipe(z.email(DIOCESE_MESSAGES.adminEmailInvalid)),
      password: z.string(),
      confirmPassword: z.string(),
      logo: z.array(z.instanceof(File)),
      removeLogo: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (v.startedOn !== '' && isFutureIsoDate(v.startedOn)) ctx.addIssue({ code: 'custom', path: ['startedOn'], message: DIOCESE_MESSAGES.startedOnFuture })
      if (v.establishedOn !== '' && isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: DIOCESE_MESSAGES.establishedOnFuture })
      else if (v.startedOn !== '' && v.establishedOn !== '' && v.establishedOn < v.startedOn) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: DIOCESE_MESSAGES.establishedOnBeforeStart })
      if (v.countryId === DIOCESE_UNITED_STATES_ID && v.zipCode.trim() !== '' && !DIOCESE_US_ZIP_PATTERN.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: DIOCESE_MESSAGES.zipUnitedStates })
      if (v.countryId !== '' && statesRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: DIOCESE_MESSAGES.stateRequired })
      if (v.logo.length > 1) ctx.addIssue({ code: 'custom', path: ['logo'], message: DIOCESE_MESSAGES.logoCount })
      const logoProblem = v.logo[0] ? validateDioceseLogo(v.logo[0]) : undefined
      if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
      if (v.password === '') {
        if (passwordRequired) ctx.addIssue({ code: 'custom', path: ['password'], message: DIOCESE_MESSAGES.passwordRequired })
        if (passwordRequired && v.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DIOCESE_MESSAGES.confirmPasswordRequired })
        else if (v.confirmPassword !== '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DIOCESE_MESSAGES.passwordMismatch })
        return
      }
      if (v.password.length < DIOCESE_FIELD_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: ['password'], message: DIOCESE_MESSAGES.passwordTooShort })
      else if (v.password.length > DIOCESE_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['password'], message: DIOCESE_MESSAGES.passwordTooLong })
      else if (!(PASSWORD_UPPER.test(v.password) && PASSWORD_LOWER.test(v.password) && PASSWORD_DIGIT.test(v.password) && PASSWORD_SPECIAL.test(v.password))) ctx.addIssue({ code: 'custom', path: ['password'], message: DIOCESE_MESSAGES.passwordWeak })
      if (v.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DIOCESE_MESSAGES.confirmPasswordRequired })
      else if (v.confirmPassword !== v.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DIOCESE_MESSAGES.passwordMismatch })
    })
