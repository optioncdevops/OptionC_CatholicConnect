import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { containsHtmlTag, isCityName, isCodeText, isPossibleZipCode, isUsPhoneNumber, isWebsiteAddress } from '@app/utilities/textRules'
import { landlineText } from '../../diocese/utils/landlineStorage'
import { LANDLINE_CODE_PATTERN, landlineError } from '../../diocese/validators/Diocese.validator'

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
  /** The most text characters of the history and notes editors (tags not counted). The columns hold more, so this is a limit of the form only (as the diocese profile's). */
  history: 500,
  notes: 500,
} as const)

/** The texts of the form rules: sentence-case sentences that name the field. The landline texts are the diocese profile's (the same rule). */
export const PARISH_MESSAGES = Object.freeze({
  codeRequired: 'Parish id is required.',
  codeTooLong: 'Parish id is too long.',
  codeInvalid: 'Parish id must start with a letter or digit and contain only letters, digits, periods, underscores and hyphens.',
  nameRequired: 'Parish name is required.',
  nameTooLong: 'Parish name is too long.',
  patronRequired: 'Patron is required.',
  patronTooLong: 'Patron is too long.',
  startedOnRequired: 'Start date is required.',
  startedOnFuture: 'Start date cannot be in the future.',
  establishedOnRequired: 'Establishment date is required.',
  establishedOnFuture: 'Establishment date cannot be in the future.',
  establishedOnBeforeStart: 'Establishment date cannot be before the start date.',
  addressLine1Required: 'Address line 1 is required.',
  addressLineTooLong: 'An address line is too long.',
  cityRequired: 'City is required.',
  cityTooLong: 'City is too long.',
  cityInvalid: 'City must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens.',
  nameHtml: 'Parish name must not contain HTML tags.',
  patronHtml: 'Patron must not contain HTML tags.',
  addressLineHtml: 'An address line must not contain HTML tags.',
  landmarkHtml: 'Landmark must not contain HTML tags.',
  countryRequired: 'Country is required.',
  stateRequired: 'State is required.',
  zipRequired: 'Zip code is required.',
  zipInvalid: 'Enter a valid zip code.',
  zipImpossible: 'Enter a valid zip code, for example 45202.',
  mobileRequired: 'Mobile number is required.',
  mobileInvalid: 'Enter a valid mobile number, for example (202) 555-0123.',
  landlineTooLong: 'Phone (landline) is too long.',
  landlineTooShort: 'Enter a landline number of at least 10 digits, including the country code.',
  emailRequired: 'Email is required.',
  emailInvalid: 'Enter a valid email address.',
  websiteInvalid: 'Enter a full website address, for example https://www.example.org.',
  landmarkTooLong: 'Landmark is too long.',
  adminFirstNameRequired: 'First name is required.',
  adminFirstNameInvalid: 'First name must contain letters only.',
  adminLastNameRequired: 'Last name is required.',
  adminLastNameInvalid: 'Last name must contain letters only.',
  adminGenderRequired: 'Gender is required.',
  adminEmailRequired: 'Administrator email is required.',
  adminEmailInvalid: 'Enter a valid administrator email address.',
  passwordRequired: 'Password is required.',
  passwordLength: 'Password must be 8 to 40 characters.',
  passwordWeak: 'Password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  passwordMismatch: 'Password and confirm password do not match.',
  clergyDuplicate: 'A priest can be chosen only once.',
  parishPriestInPastors: 'The parish priest cannot also be one of the pastors.',
} as const)

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const PERSON_NAME_PATTERN = /^[\p{L} .'-]+$/u
const PASSWORD_STRENGTH_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/**
 * The schema of the parish form (every field is text; `toInput` of the module turns it into the API body). On an add the administrator
 * account (names, gender, e-mail and the password typed twice) is required and the clergy are chosen; an edit neither shows nor sends the
 * account (the API keeps it), so none of its rules apply, and the clergy are not edited here.
 */
export const parishSchema = (isNew: boolean, codeRequired = false) =>
  z
    .object({
      code: codeRequired
        ? z.string().trim().min(1, PARISH_MESSAGES.codeRequired).max(PARISH_FIELD_LIMITS.code, PARISH_MESSAGES.codeTooLong).refine(isCodeText, PARISH_MESSAGES.codeInvalid)
        : z.string().trim().max(PARISH_FIELD_LIMITS.code, PARISH_MESSAGES.codeTooLong).refine(isCodeText, PARISH_MESSAGES.codeInvalid),
      name: z.string().trim().min(1, PARISH_MESSAGES.nameRequired).max(PARISH_FIELD_LIMITS.name, PARISH_MESSAGES.nameTooLong).refine((value) => !containsHtmlTag(value), PARISH_MESSAGES.nameHtml),
      patron: z.string().trim().min(1, PARISH_MESSAGES.patronRequired).max(PARISH_FIELD_LIMITS.patron, PARISH_MESSAGES.patronTooLong).refine((value) => !containsHtmlTag(value), PARISH_MESSAGES.patronHtml),
      startedOn: z.string().min(1, PARISH_MESSAGES.startedOnRequired).refine((value) => !isFutureIsoDate(value), PARISH_MESSAGES.startedOnFuture),
      establishedOn: z.string().min(1, PARISH_MESSAGES.establishedOnRequired).refine((value) => !isFutureIsoDate(value), PARISH_MESSAGES.establishedOnFuture),
      addressLine1: z.string().trim().min(1, PARISH_MESSAGES.addressLine1Required).max(PARISH_FIELD_LIMITS.address, PARISH_MESSAGES.addressLineTooLong).refine((value) => !containsHtmlTag(value), PARISH_MESSAGES.addressLineHtml),
      addressLine2: z.string().trim().max(PARISH_FIELD_LIMITS.address, PARISH_MESSAGES.addressLineTooLong).refine((value) => !containsHtmlTag(value), PARISH_MESSAGES.addressLineHtml),
      city: z.string().trim().min(1, PARISH_MESSAGES.cityRequired).max(PARISH_FIELD_LIMITS.city, PARISH_MESSAGES.cityTooLong).refine(isCityName, PARISH_MESSAGES.cityInvalid),
      countryId: z.string().min(1, PARISH_MESSAGES.countryRequired),
      stateId: z.string().min(1, PARISH_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, PARISH_MESSAGES.zipRequired).regex(ZIP_PATTERN, PARISH_MESSAGES.zipInvalid).refine(isPossibleZipCode, PARISH_MESSAGES.zipImpossible),
      mobile: z.string().trim().min(1, PARISH_MESSAGES.mobileRequired).max(PARISH_FIELD_LIMITS.phone, PARISH_MESSAGES.mobileInvalid).regex(PHONE_PATTERN, PARISH_MESSAGES.mobileInvalid).refine(isUsPhoneNumber, PARISH_MESSAGES.mobileInvalid),
      landlineCountryCode: z.string(),
      landline: z.string().trim(),
      email: z.string().trim().min(1, PARISH_MESSAGES.emailRequired).max(PARISH_FIELD_LIMITS.email, PARISH_MESSAGES.emailInvalid).pipe(z.email(PARISH_MESSAGES.emailInvalid)),
      website: z.string().trim().max(PARISH_FIELD_LIMITS.website, PARISH_MESSAGES.websiteInvalid).refine(isWebsiteAddress, PARISH_MESSAGES.websiteInvalid),
      history: z.string(),
      notes: z.string(),
      vicariateId: z.string(),
      landmark: z.string().trim().max(PARISH_FIELD_LIMITS.landmark, PARISH_MESSAGES.landmarkTooLong).refine((value) => !containsHtmlTag(value), PARISH_MESSAGES.landmarkHtml),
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
      const landlineMessage = landlineError(v.landlineCountryCode, v.landline)
      const stored = landlineText(v.landlineCountryCode, v.landline)
      const landlinePath = LANDLINE_CODE_PATTERN.test(v.landlineCountryCode) ? 'landline' : 'landlineCountryCode'
      if (landlineMessage !== '') ctx.addIssue({ code: 'custom', path: [landlinePath], message: landlineMessage })
      else if (stored.length > PARISH_FIELD_LIMITS.phone) ctx.addIssue({ code: 'custom', path: ['landline'], message: PARISH_MESSAGES.landlineTooLong })
      // The API accepts a landline of at least ten digits (the code included), so a short number of another country is refused here, before the call.
      else if (stored !== '' && stored.replace(/\D/g, '').length < 10) ctx.addIssue({ code: 'custom', path: ['landline'], message: PARISH_MESSAGES.landlineTooShort })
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
