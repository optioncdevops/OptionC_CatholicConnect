import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/**
 * Text limits of the parish form: the column sizes of dbo.Parish and dbo.UserDetails and the password rule of the API; the API
 * validators (`ParishBaseDTOValidator`, `ParishDTOValidator`, `ParishUpdateDTOValidator`) are authoritative.
 */
export const PARISH_FIELD_LIMITS = Object.freeze({
  code: 20,
  name: 250,
  patron: 250,
  parishPriest: 150,
  address: 255,
  city: 100,
  zip: 10,
  email: 255,
  phone: 20,
  phoneMinDigits: 10,
  website: 255,
  adminName: 100,
  passwordMin: 8,
  passwordMax: 40,
  clergyMax: 100,
} as const)

/** The parish logo: PNG or JPEG, at most 1 MB (the API checks the content of the file as well). */
export const PARISH_FILE_LIMITS = Object.freeze({
  maxSizeMb: 1,
  extensions: ['png', 'jpg', 'jpeg'],
} as const)

/** The id of the United States in dbo.Country: the zip code of that country is 5 digits or ZIP+4. */
export const PARISH_UNITED_STATES_COUNTRY_ID = '1'

/** The zip code of the United States: 5 digits, or 5 digits, a dash and 4 digits (ZIP+4). */
export const PARISH_US_ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** The values the gender radio group can hold (0 male, 1 female). */
const GENDER_VALUES: readonly string[] = ['0', '1']
/** The values of the Customers Type (1 Active Customers, 2 Non-Customers, 3 Former Customers, 4 Temporarily Closed). */
const CUSTOMERS_TYPE_VALUES: readonly string[] = ['1', '2', '3', '4']
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE = /^\(\d{3}\) \d{3}-\d{4}$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

/** Every text the form validation shows (Title Case, the field named, the same wording as the API where it has one). */
export const PARISH_MESSAGES = Object.freeze({
  codeRequired: 'Parish Code Is Required.',
  codeTooLong: 'Parish Code Is Too Long.',
  nameRequired: 'Parish Name Is Required.',
  nameTooLong: 'Parish Name Is Too Long.',
  patronRequired: 'Patron Is Required.',
  patronTooLong: 'Patron Is Too Long.',
  dioceseRequired: 'Diocese Is Required.',
  parishPriestTooLong: 'Parish Priest Name Is Too Long.',
  customersTypeRequired: 'Category Is Required.',
  startedOnFuture: 'Start Date Cannot Be In The Future.',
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
  zipInvalid: 'Enter A Valid Zip Code.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  landlineInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailRequired: 'Parish Email Is Required.',
  emailTooLong: 'Parish Email Is Too Long.',
  emailInvalid: 'Enter A Valid Parish Email Address.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
  adminFirstNameRequired: 'First Name Is Required.',
  adminFirstNameTooLong: 'First Name Is Too Long.',
  adminLastNameRequired: 'Last Name Is Required.',
  adminLastNameTooLong: 'Last Name Is Too Long.',
  adminGenderRequired: 'Gender Is Required.',
  adminEmailRequired: 'Email Is Required.',
  adminEmailTooLong: 'Email Is Too Long.',
  adminEmailInvalid: 'Enter A Valid Email Address.',
  clergyInvalid: 'Enter A Valid Parish Priest, Pastor Or Clergy Selection.',
  clergyDuplicate: 'A Person Can Hold Only One Place In The Parish Priest, Pastors And Clergy Selection.',
  parishPriestAlsoPastor: 'The Parish Priest Cannot Also Be One Of The Pastors.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: `Password Must Be At Least ${String(PARISH_FIELD_LIMITS.passwordMin)} Characters.`,
  passwordTooLong: 'Password Is Too Long.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  passwordMismatch: 'Password And Confirm Password Do Not Match.',
  logoType: 'Parish Logo Must Be A PNG Or JPEG Image.',
  logoTooLarge: `Parish Logo Must Be ${String(PARISH_FILE_LIMITS.maxSizeMb)} MB Or Smaller.`,
})

/** The hint under the password field: the rule the API enforces. */
export const PARISH_PASSWORD_RULE_HINT = `${String(PARISH_FIELD_LIMITS.passwordMin)} to ${String(PARISH_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** The problem with a chosen logo file (its type or its size), or `undefined` when the file is acceptable. */
export const validateParishLogo = (file: File): string | undefined => {
  const extension = file.name.split('.').pop()?.toLowerCase() ?? ''
  if (!PARISH_FILE_LIMITS.extensions.some((allowed) => allowed === extension)) return PARISH_MESSAGES.logoType
  return file.size > megabytesToBytes(PARISH_FILE_LIMITS.maxSizeMb) ? PARISH_MESSAGES.logoTooLarge : undefined
}

const validPhone = (value: string) => PHONE.test(value)
const requiredText = (required: string, max: number, tooLong: string) => z.string().trim().min(1, required).max(max, tooLong)
const optionalText = (max: number, tooLong: string) => z.string().trim().max(max, tooLong)

const isHttpUrl = (value: string) => {
  try {
    const url = new URL(value)
    return url.protocol === 'http:' || url.protocol === 'https:'
  } catch {
    return false
  }
}

/**
 * The schema of the form, a preview of the API validators that shows the same texts. The server stays authoritative: it also checks that the
 * code and the e-mails are free, the country is active, the state belongs to it, the parish priest, pastors and clergy fit the diocese and are free, and the
 * logo by its content. `isCreate` is true on an add (the diocese is chosen, the parish priest, pastors and clergy are checked and the administrator account (name, gender, e-mail and
 * the password typed twice) is required; an update changes none of them and neither shows nor sends the account, which the API keeps).
 * `statesRequired` says whether a country has states (`GetParishOptions` -> `hasStates`): the State is required only for such a country.
 */
export const parishSchema = (isCreate: boolean, statesRequired: (countryId: string) => boolean) =>
  z
    .object({
      dioceseId: z.string(),
      code: requiredText(PARISH_MESSAGES.codeRequired, PARISH_FIELD_LIMITS.code, PARISH_MESSAGES.codeTooLong),
      name: requiredText(PARISH_MESSAGES.nameRequired, PARISH_FIELD_LIMITS.name, PARISH_MESSAGES.nameTooLong),
      patron: requiredText(PARISH_MESSAGES.patronRequired, PARISH_FIELD_LIMITS.patron, PARISH_MESSAGES.patronTooLong),
      parishPriest: z.string().trim().max(PARISH_FIELD_LIMITS.parishPriest, PARISH_MESSAGES.parishPriestTooLong),
      startedOn: z.string(),
      establishedOn: z.string(),
      addressLine1: requiredText(PARISH_MESSAGES.addressLine1Required, PARISH_FIELD_LIMITS.address, PARISH_MESSAGES.addressLine1TooLong),
      addressLine2: optionalText(PARISH_FIELD_LIMITS.address, PARISH_MESSAGES.addressLine2TooLong),
      city: requiredText(PARISH_MESSAGES.cityRequired, PARISH_FIELD_LIMITS.city, PARISH_MESSAGES.cityTooLong),
      countryId: z.string().min(1, PARISH_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: requiredText(PARISH_MESSAGES.zipRequired, PARISH_FIELD_LIMITS.zip, PARISH_MESSAGES.zipTooLong).refine((value) => value === '' || PARISH_US_ZIP_PATTERN.test(value), PARISH_MESSAGES.zipInvalid),
      mobile: z.string().trim().min(1, PARISH_MESSAGES.mobileRequired).refine(validPhone, PARISH_MESSAGES.mobileInvalid),
      landline: z.string().trim().refine((v) => v === '' || validPhone(v), PARISH_MESSAGES.landlineInvalid),
      email: z.string().trim().min(1, PARISH_MESSAGES.emailRequired).max(PARISH_FIELD_LIMITS.email, PARISH_MESSAGES.emailTooLong).pipe(z.email(PARISH_MESSAGES.emailInvalid)),
      website: z.string().trim().refine((v) => v === '' || (v.length <= PARISH_FIELD_LIMITS.website && isHttpUrl(v)), PARISH_MESSAGES.websiteInvalid),
      isMemberRegistrationEnabled: z.boolean(),
      customersType: z.string().refine((value) => CUSTOMERS_TYPE_VALUES.includes(value), PARISH_MESSAGES.customersTypeRequired),
      adminFirstName: isCreate ? requiredText(PARISH_MESSAGES.adminFirstNameRequired, PARISH_FIELD_LIMITS.adminName, PARISH_MESSAGES.adminFirstNameTooLong) : z.string(),
      adminLastName: isCreate ? requiredText(PARISH_MESSAGES.adminLastNameRequired, PARISH_FIELD_LIMITS.adminName, PARISH_MESSAGES.adminLastNameTooLong) : z.string(),
      adminGender: isCreate ? z.string().refine((v) => GENDER_VALUES.includes(v), PARISH_MESSAGES.adminGenderRequired) : z.string(),
      adminEmail: isCreate ? z.string().trim().min(1, PARISH_MESSAGES.adminEmailRequired).max(PARISH_FIELD_LIMITS.email, PARISH_MESSAGES.adminEmailTooLong).pipe(z.email(PARISH_MESSAGES.adminEmailInvalid)) : z.string(),
      password: z.string(),
      confirmPassword: z.string(),
      pastorId: z.string().nullable(),
      pastorIds: z.array(z.string()),
      associatePastorIds: z.array(z.string()),
      assistantPastorIds: z.array(z.string()),
      logo: z.array(z.instanceof(File)).max(1),
      removeLogo: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (isCreate && v.dioceseId === '') ctx.addIssue({ code: 'custom', path: ['dioceseId'], message: PARISH_MESSAGES.dioceseRequired })
      if (v.startedOn !== '' && isFutureIsoDate(v.startedOn)) ctx.addIssue({ code: 'custom', path: ['startedOn'], message: PARISH_MESSAGES.startedOnFuture })
      if (v.establishedOn !== '' && isFutureIsoDate(v.establishedOn)) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: PARISH_MESSAGES.establishedOnFuture })
      else if (v.startedOn !== '' && v.establishedOn !== '' && v.establishedOn < v.startedOn) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: PARISH_MESSAGES.establishedOnBeforeStart })
      if (v.countryId !== '' && statesRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: PARISH_MESSAGES.stateRequired })
      const logoProblem = v.logo[0] ? validateParishLogo(v.logo[0]) : undefined
      if (logoProblem) ctx.addIssue({ code: 'custom', path: ['logo'], message: logoProblem })
      if (isCreate) {
        const chosen = [...(v.pastorId ? [v.pastorId] : []), ...v.pastorIds, ...v.associatePastorIds, ...v.assistantPastorIds]
        if (v.pastorIds.length > PARISH_FIELD_LIMITS.clergyMax) ctx.addIssue({ code: 'custom', path: ['pastorIds'], message: PARISH_MESSAGES.clergyInvalid })
        else if (v.associatePastorIds.length > PARISH_FIELD_LIMITS.clergyMax || v.assistantPastorIds.length > PARISH_FIELD_LIMITS.clergyMax) ctx.addIssue({ code: 'custom', path: ['associatePastorIds'], message: PARISH_MESSAGES.clergyInvalid })
        else if (v.pastorId && v.pastorIds.includes(v.pastorId)) ctx.addIssue({ code: 'custom', path: ['pastorIds'], message: PARISH_MESSAGES.parishPriestAlsoPastor })
        else if (new Set(chosen).size !== chosen.length) ctx.addIssue({ code: 'custom', path: ['associatePastorIds'], message: PARISH_MESSAGES.clergyDuplicate })
      }
      if (!isCreate) return
      if (v.password === '') {
        ctx.addIssue({ code: 'custom', path: ['password'], message: PARISH_MESSAGES.passwordRequired })
        if (v.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PARISH_MESSAGES.confirmPasswordRequired })
        return
      }
      if (v.password.length < PARISH_FIELD_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: ['password'], message: PARISH_MESSAGES.passwordTooShort })
      else if (v.password.length > PARISH_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['password'], message: PARISH_MESSAGES.passwordTooLong })
      else if (!(PASSWORD_UPPER.test(v.password) && PASSWORD_LOWER.test(v.password) && PASSWORD_DIGIT.test(v.password) && PASSWORD_SPECIAL.test(v.password))) ctx.addIssue({ code: 'custom', path: ['password'], message: PARISH_MESSAGES.passwordWeak })
      if (v.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PARISH_MESSAGES.confirmPasswordRequired })
      else if (v.confirmPassword !== v.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PARISH_MESSAGES.passwordMismatch })
    })
