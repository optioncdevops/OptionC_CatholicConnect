import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the parish screens: a preview of the API validators (`ParishPlaceBaseDTOValidator`, `ParishDTOValidator`,
 * `ParishUpdateDTOValidator`, authoritative) with the same limits (the dbo.Parish and dbo.UserDetails column sizes) and the legacy formats
 * (zip code, at least 10 digits for a phone, the password strength rule). Whether the Id is required depends on the diocese setting, which
 * the server decides, so the form only limits its length.
 */

/** Column sizes of dbo.Parish and dbo.UserDetails and the password length of the API validator. */
export const PARISH_FIELD_LIMITS = Object.freeze({
  code: 20,
  name: 250,
  patron: 250,
  address: 255,
  city: 100,
  zip: 10,
  phone: 20,
  email: 255,
  website: 255,
  landmark: 255,
  adminName: 100,
  passwordMin: 8,
  passwordMax: 40,
} as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const PARISH_MESSAGES = Object.freeze({
  codeTooLong: 'Parish Id Is Too Long.',
  nameRequired: 'Parish Name Is Required.',
  nameTooLong: 'Parish Name Is Too Long.',
  patronRequired: 'Patron Is Required.',
  patronTooLong: 'Patron Is Too Long.',
  startedOnRequired: 'Start Date Is Required.',
  startedOnFuture: 'Start Date Cannot Be In The Future.',
  establishedOnRequired: 'Establishment Date Is Required.',
  establishedOnFuture: 'Establishment Date Cannot Be In The Future.',
  establishedOnBeforeStart: 'Establishment Date Cannot Be Before The Start Date.',
  addressLine1Required: 'Address Line 1 Is Required.',
  addressLineTooLong: 'An Address Line Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Enter A Valid Zip Code.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  landlineInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
  landmarkTooLong: 'Landmark Is Too Long.',
  adminFirstNameRequired: 'First Name Is Required.',
  adminFirstNameInvalid: 'First Name Must Contain Letters Only.',
  adminLastNameRequired: 'Last Name Is Required.',
  adminLastNameInvalid: 'Last Name Must Contain Letters Only.',
  adminGenderRequired: 'Gender Is Required.',
  adminEmailRequired: 'Administrator Email Is Required.',
  adminEmailInvalid: 'Enter A Valid Administrator Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordLength: 'Password Must Be 8 To 40 Characters.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordMismatch: 'Password And Confirm Password Do Not Match.',
  clergyDuplicate: 'A Priest Can Be Chosen Only Once.',
  parishPriestInPastors: 'The Parish Priest Cannot Also Be One Of The Pastors.',
} as const)

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const WEBSITE_PATTERN = /^https?:\/\/\S+$/i
const PERSON_NAME_PATTERN = /^[\p{L} .'-]+$/u
const PASSWORD_STRENGTH_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/**
 * The schema of the parish form (every field is text; `toInput` of the module turns it into the API body). On an add the administrator
 * account (names, gender, e-mail and the password typed twice) is required and the clergy are chosen; an edit neither shows nor sends the
 * account (the API keeps it), so none of its rules apply, and the clergy are not edited here.
 */
export const parishSchema = (isNew: boolean) =>
  z
    .object({
      code: z.string().trim().max(PARISH_FIELD_LIMITS.code, PARISH_MESSAGES.codeTooLong),
      name: z.string().trim().min(1, PARISH_MESSAGES.nameRequired).max(PARISH_FIELD_LIMITS.name, PARISH_MESSAGES.nameTooLong),
      patron: z.string().trim().min(1, PARISH_MESSAGES.patronRequired).max(PARISH_FIELD_LIMITS.patron, PARISH_MESSAGES.patronTooLong),
      startedOn: z.string().min(1, PARISH_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), PARISH_MESSAGES.startedOnFuture),
      establishedOn: z.string().min(1, PARISH_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), PARISH_MESSAGES.establishedOnFuture),
      addressLine1: z.string().trim().min(1, PARISH_MESSAGES.addressLine1Required).max(PARISH_FIELD_LIMITS.address, PARISH_MESSAGES.addressLineTooLong),
      addressLine2: z.string().trim().max(PARISH_FIELD_LIMITS.address, PARISH_MESSAGES.addressLineTooLong),
      city: z.string().trim().min(1, PARISH_MESSAGES.cityRequired).max(PARISH_FIELD_LIMITS.city, PARISH_MESSAGES.cityTooLong),
      countryId: z.string().min(1, PARISH_MESSAGES.countryRequired),
      stateId: z.string().min(1, PARISH_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, PARISH_MESSAGES.zipRequired).regex(ZIP_PATTERN, PARISH_MESSAGES.zipInvalid),
      mobile: z.string().trim().min(1, PARISH_MESSAGES.mobileRequired).max(PARISH_FIELD_LIMITS.phone, PARISH_MESSAGES.mobileInvalid).regex(PHONE_PATTERN, PARISH_MESSAGES.mobileInvalid),
      landline: z.string().trim().max(PARISH_FIELD_LIMITS.phone, PARISH_MESSAGES.landlineInvalid).refine((value) => value === '' || PHONE_PATTERN.test(value), PARISH_MESSAGES.landlineInvalid),
      email: z.string().trim().min(1, PARISH_MESSAGES.emailRequired).max(PARISH_FIELD_LIMITS.email, PARISH_MESSAGES.emailInvalid).pipe(z.email(PARISH_MESSAGES.emailInvalid)),
      website: z.string().trim().max(PARISH_FIELD_LIMITS.website, PARISH_MESSAGES.websiteInvalid).refine((value) => value === '' || WEBSITE_PATTERN.test(value), PARISH_MESSAGES.websiteInvalid),
      history: z.string(),
      notes: z.string(),
      vicariateId: z.string(),
      landmark: z.string().trim().max(PARISH_FIELD_LIMITS.landmark, PARISH_MESSAGES.landmarkTooLong),
      pastorId: z.string(),
      pastorIds: z.array(z.string()),
      associatePastorIds: z.array(z.string()),
      assistantPastorIds: z.array(z.string()),
      adminFirstName: isNew ? z.string().trim().min(1, PARISH_MESSAGES.adminFirstNameRequired).max(PARISH_FIELD_LIMITS.adminName, PARISH_MESSAGES.adminFirstNameInvalid).regex(PERSON_NAME_PATTERN, PARISH_MESSAGES.adminFirstNameInvalid) : z.string(),
      adminLastName: isNew ? z.string().trim().min(1, PARISH_MESSAGES.adminLastNameRequired).max(PARISH_FIELD_LIMITS.adminName, PARISH_MESSAGES.adminLastNameInvalid).regex(PERSON_NAME_PATTERN, PARISH_MESSAGES.adminLastNameInvalid) : z.string(),
      adminGender: isNew ? z.string().min(1, PARISH_MESSAGES.adminGenderRequired) : z.string(),
      adminEmail: isNew ? z.string().trim().min(1, PARISH_MESSAGES.adminEmailRequired).max(PARISH_FIELD_LIMITS.email, PARISH_MESSAGES.adminEmailInvalid).pipe(z.email(PARISH_MESSAGES.adminEmailInvalid)) : z.string(),
      adminPassword: z.string(),
      adminConfirmPassword: z.string(),
    })
    .superRefine((v, ctx) => {
      if (v.startedOn !== '' && v.establishedOn !== '' && v.establishedOn < v.startedOn) ctx.addIssue({ code: 'custom', path: ['establishedOn'], message: PARISH_MESSAGES.establishedOnBeforeStart })
      if (isNew) {
        if (v.adminPassword === '') ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: PARISH_MESSAGES.passwordRequired })
        else if (v.adminPassword.length < PARISH_FIELD_LIMITS.passwordMin || v.adminPassword.length > PARISH_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: PARISH_MESSAGES.passwordLength })
        else if (!PASSWORD_STRENGTH_PATTERN.test(v.adminPassword)) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: PARISH_MESSAGES.passwordWeak })
        if (v.adminPassword !== v.adminConfirmPassword) ctx.addIssue({ code: 'custom', path: ['adminConfirmPassword'], message: PARISH_MESSAGES.passwordMismatch })
      }
      if (!isNew) return
      if (v.pastorId !== '' && v.pastorIds.includes(v.pastorId)) ctx.addIssue({ code: 'custom', path: ['pastorIds'], message: PARISH_MESSAGES.parishPriestInPastors })
      const chosen = [v.pastorId, ...v.pastorIds, ...v.associatePastorIds, ...v.assistantPastorIds].filter((id) => id !== '')
      if (new Set(chosen).size !== chosen.length) ctx.addIssue({ code: 'custom', path: ['assistantPastorIds'], message: PARISH_MESSAGES.clergyDuplicate })
    })

/** The import file rules of the API (`ParishImportLimits`): one Excel workbook (.xlsx) of at most 2 MB and 1,000 rows. */
export const PARISH_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 1000, extensions: ['xlsx'] } as const)

/** The texts of the import file check: Title Case sentences that name the field. */
export const PARISH_IMPORT_MESSAGES = Object.freeze({
  fileRequired: 'File Is Required.',
  fileEmpty: 'File Is Empty.',
  fileType: 'File Must Be An Excel Workbook (.xlsx).',
  fileSize: 'File Must Be At Most 2 MB.',
} as const)

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with the chosen import file (none chosen, empty, wrong type, larger than the limit), or `undefined` when it is acceptable. The upload step uses it before the post. */
export const validateParishImportFile = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = PARISH_IMPORT_LIMITS.extensions
  if (!file) return PARISH_IMPORT_MESSAGES.fileRequired
  if (!allowed.includes(extensionOf(file.name))) return PARISH_IMPORT_MESSAGES.fileType
  if (file.size === 0) return PARISH_IMPORT_MESSAGES.fileEmpty
  if (file.size > megabytesToBytes(PARISH_IMPORT_LIMITS.maxSizeMb)) return PARISH_IMPORT_MESSAGES.fileSize
  return undefined
}

/** The logo rules of the API (the same image rules as the pastor photo, `DioceseImageDTOValidator`): a PNG or JPEG of at most 1 MB. */
export const PARISH_LOGO_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the logo check: Title Case sentences that name the field. */
export const PARISH_LOGO_MESSAGES = Object.freeze({
  logoRequired: 'Logo Is Required.',
  logoEmpty: 'Logo Is Empty.',
  logoType: 'Logo Must Be A PNG Or JPEG Image.',
  logoSize: 'Logo Must Be 1 MB Or Smaller.',
} as const)

/** The problem with a chosen logo (none chosen, empty, not a PNG or JPEG, larger than 1 MB), or `undefined` when it is acceptable. The API checks the content too. */
export const validateParishLogo = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = PARISH_LOGO_LIMITS.extensions
  if (!file) return PARISH_LOGO_MESSAGES.logoRequired
  if (!allowed.includes(extensionOf(file.name))) return PARISH_LOGO_MESSAGES.logoType
  if (file.size === 0) return PARISH_LOGO_MESSAGES.logoEmpty
  if (file.size > megabytesToBytes(PARISH_LOGO_LIMITS.maxSizeMb)) return PARISH_LOGO_MESSAGES.logoSize
  return undefined
}
