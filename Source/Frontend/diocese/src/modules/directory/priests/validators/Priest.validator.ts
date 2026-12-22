import { z } from 'zod'
import { isFutureIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { containsHtmlTag, isCityName, isPossibleZipCode, isUsPhoneNumber } from '@app/utilities/textRules'

/*
 * Form rules of the Pastors screens: a preview of the API validators (`PriestBaseDTOValidator`, `PriestDTOValidator`, `PriestUpdateDTOValidator`, the row validators of the tabs
 * and the image validators, all authoritative) with the same limits (the dbo.UserDetails and Diocese.Person column sizes) and the legacy formats (mobile mask, zip code, the
 * password strength rule). The legacy form required the blood group and the designation, so they are required here.
 */

/** Column sizes of dbo.UserDetails and the Diocese.Person tables, and the password length of the API validator. */
export const PRIEST_FIELD_LIMITS = Object.freeze({
  name: 100,
  middleName: 50,
  email: 255,
  mobile: 14,
  consecrators: 150,
  address: 255,
  city: 100,
  zip: 10,
  sacramentPerson: 50,
  sacramentText: 150,
  anointingPlace: 100,
  institution: 200,
  educationNotes: 1000,
  notes: 1000,
  head: 50,
  formationPlace: 150,
  passwordMin: 8,
  passwordMax: 40,
  earliestYear: 1900,
} as const)

/** The education level up to which no program is asked for (the legacy rule: a program is asked for above level 3). */
export const PRIEST_LAST_LEVEL_WITHOUT_PROGRAMS = 3

/** The image rules of the API (`PriestLimits.ImageMaxBytes`, `DioceseImageDTOValidator`): a PNG or JPEG of at most 1 MB. */
export const PRIEST_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const PRIEST_MESSAGES = Object.freeze({
  roleRequired: 'Role is required.',
  firstNameRequired: 'First name is required.',
  firstNameTooLong: 'First name is too long.',
  middleNameTooLong: 'Middle name is too long.',
  lastNameRequired: 'Last name is required.',
  lastNameTooLong: 'Last name is too long.',
  birthDateRequired: 'Date of birth is required.',
  birthDateFuture: 'Date of birth cannot be in the future.',
  bloodGroupRequired: 'Blood group is required.',
  designationRequired: 'Designation is required.',
  consecratorsTooLong: 'Consecrators is too long.',
  mobileRequired: 'Mobile number is required.',
  mobileInvalid: 'Enter a valid mobile number, for example (202) 555-0123.',
  nameHtml: 'A name must not contain HTML tags.',
  consecratorsHtml: 'Consecrators must not contain HTML tags.',
  addressLineHtml: 'An address line must not contain HTML tags.',
  cityInvalid: 'City must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens.',
  mailingCityInvalid: 'Mailing city must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens.',
  sacramentTextHtml: 'A sacrament text must not contain HTML tags.',
  institutionHtml: 'Institution must not contain HTML tags.',
  educationNotesHtml: 'Other notes must not contain HTML tags.',
  notesHtml: 'Tags must not contain HTML tags.',
  headHtml: 'Head of institution must not contain HTML tags.',
  placeHtml: 'Place must not contain HTML tags.',
  emailRequired: 'Email is required.',
  emailInvalid: 'Enter a valid email address.',
  addressLine1Required: 'Address line 1 is required.',
  addressLineTooLong: 'An address line is too long.',
  cityRequired: 'City is required.',
  cityTooLong: 'City is too long.',
  countryRequired: 'Country is required.',
  stateRequired: 'State is required.',
  zipRequired: 'Zip code is required.',
  zipInvalid: 'Enter a valid zip code.',
  zipImpossible: 'Enter a valid zip code, for example 45202.',
  mailingAddressLine1Required: 'Mailing address line 1 is required.',
  mailingCityRequired: 'Mailing city is required.',
  mailingCountryRequired: 'Mailing country is required.',
  mailingStateRequired: 'Mailing state is required.',
  mailingZipRequired: 'Mailing zip code is required.',
  mailingZipInvalid: 'Enter a valid mailing zip code.',
  loginEmailRequired: 'User name is required for sign-in access.',
  loginEmailInvalid: 'Enter a valid user name as an email address.',
  passwordRequired: 'Password is required.',
  passwordLength: 'Password must be 8 to 40 characters.',
  passwordWeak: 'Password must contain an upper-case letter, a lower-case letter, a digit and a special character.',
  passwordMismatch: 'Password and confirm password do not match.',
  sacramentTextTooLong: 'A sacrament text is too long.',
  sacramentDateFuture: 'A sacrament date cannot be in the future.',
  sacramentDateOrder: 'Sacrament dates must follow the order Baptism, Eucharist, Confirmation, Ordination.',
  educationLevelRequired: 'Education level is required.',
  educationProgramRequired: 'Program is required for this education level.',
  institutionRequired: 'Institution is required.',
  institutionTooLong: 'Institution is too long.',
  educationNotesTooLong: 'Other notes must be 1000 characters or fewer.',
  notesTooLong: 'Tags must be 1000 characters or fewer.',
  yearRequired: 'Year of passing is required.',
  yearInvalid: 'Year of passing must be between 1900 and this year.',
  stageRequired: 'Formation stage is required.',
  headRequired: 'Head of institution is required.',
  headTooLong: 'Head of institution is too long.',
  dateFromRequired: 'Date from is required.',
  dateToRequired: 'Date to is required.',
  dateInFuture: 'Formation dates cannot be in the future.',
  datesOrder: 'Date to must be on or after date from.',
  placeTooLong: 'Place is too long.',
  imageRequired: 'An image is required.',
  imageEmpty: 'The image is empty.',
  imageType: 'An image must be a PNG or JPEG image.',
  imageSize: 'An image must be 1 MB or smaller.',
} as const)

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const PASSWORD_STRENGTH_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** A plain text of at most `max` characters that carries no HTML tag (empty is allowed; a required field adds its own `min`). */
const optionalText = (max: number, message: string, htmlMessage: string) => z.string().trim().max(max, message).refine((value) => !containsHtmlTag(value), htmlMessage)

const educationRowSchemaShape = z.object({
  key: z.string(),
  educationLevelId: z.string(),
  educationLevelName: z.string(),
  educationProgramId: z.string(),
  educationProgramName: z.string(),
  institution: z.string(),
  yearOfPassing: z.string(),
  notes: z.string(),
})

const formationRowSchemaShape = z.object({
  key: z.string(),
  formationStageId: z.string(),
  formationStageName: z.string(),
  institution: z.string(),
  dateFrom: z.string(),
  dateTo: z.string(),
  place: z.string(),
  head: z.string(),
})

const sacramentSchema = z.object({
  baptismDate: z.string(),
  baptismGodFather: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  baptismGodMother: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  baptismParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  baptismPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  baptismPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  eucharistDate: z.string(),
  eucharistParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  eucharistPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  eucharistPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  confirmationDate: z.string(),
  confirmationParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  confirmationPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  confirmationPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  ordinationDate: z.string(),
  ordinationParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  ordinationBishop: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  ordinationPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  anointingDate: z.string(),
  anointingPlace: optionalText(PRIEST_FIELD_LIMITS.anointingPlace, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  anointingParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  anointingPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  burialPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
  burialRites: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong, PRIEST_MESSAGES.sacramentTextHtml),
})

/**
 * The schema of the pastor form (every field is text, a boolean or a list of rows; `toInput` of the module turns it into the API body). On an add the role is chosen and the
 * password is required when sign-in access is on; on an edit the role and the parish are not edited and the password is typed only to change it.
 */
export const priestSchema = (isNew: boolean) =>
  z
    .object({
      roleId: z.string(),
      parishId: z.string(),
      isParishPriest: z.boolean(),
      prefixId: z.string(),
      firstName: z.string().trim().min(1, PRIEST_MESSAGES.firstNameRequired).max(PRIEST_FIELD_LIMITS.name, PRIEST_MESSAGES.firstNameTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.nameHtml),
      middleName: optionalText(PRIEST_FIELD_LIMITS.middleName, PRIEST_MESSAGES.middleNameTooLong, PRIEST_MESSAGES.nameHtml),
      lastName: z.string().trim().min(1, PRIEST_MESSAGES.lastNameRequired).max(PRIEST_FIELD_LIMITS.name, PRIEST_MESSAGES.lastNameTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.nameHtml),
      birthDate: z.string().min(1, PRIEST_MESSAGES.birthDateRequired).refine((value) => !isFutureIsoDate(value), PRIEST_MESSAGES.birthDateFuture),
      bloodGroupId: z.string().min(1, PRIEST_MESSAGES.bloodGroupRequired),
      designationId: z.string().min(1, PRIEST_MESSAGES.designationRequired),
      consecrators: optionalText(PRIEST_FIELD_LIMITS.consecrators, PRIEST_MESSAGES.consecratorsTooLong, PRIEST_MESSAGES.consecratorsHtml),
      missionParishId: z.string(),
      mobile: z.string().trim().min(1, PRIEST_MESSAGES.mobileRequired).refine(isUsPhoneNumber, PRIEST_MESSAGES.mobileInvalid),
      contactEmail: z.string().trim().min(1, PRIEST_MESSAGES.emailRequired).max(PRIEST_FIELD_LIMITS.email, PRIEST_MESSAGES.emailInvalid).pipe(z.email(PRIEST_MESSAGES.emailInvalid)),
      addressLine1: z.string().trim().min(1, PRIEST_MESSAGES.addressLine1Required).max(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.addressLineHtml),
      addressLine2: optionalText(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong, PRIEST_MESSAGES.addressLineHtml),
      city: z.string().trim().min(1, PRIEST_MESSAGES.cityRequired).max(PRIEST_FIELD_LIMITS.city, PRIEST_MESSAGES.cityTooLong).refine(isCityName, PRIEST_MESSAGES.cityInvalid),
      countryId: z.string().min(1, PRIEST_MESSAGES.countryRequired),
      stateId: z.string().min(1, PRIEST_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, PRIEST_MESSAGES.zipRequired).regex(ZIP_PATTERN, PRIEST_MESSAGES.zipInvalid).refine(isPossibleZipCode, PRIEST_MESSAGES.zipImpossible),
      mailingSameAsAddress: z.boolean(),
      mailingAddressLine1: optionalText(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong, PRIEST_MESSAGES.addressLineHtml),
      mailingAddressLine2: optionalText(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong, PRIEST_MESSAGES.addressLineHtml),
      mailingCity: z.string().trim().max(PRIEST_FIELD_LIMITS.city, PRIEST_MESSAGES.cityTooLong).refine(isCityName, PRIEST_MESSAGES.mailingCityInvalid),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim(),
      hasPortalAccess: z.boolean(),
      loginEmail: z.string().trim().max(PRIEST_FIELD_LIMITS.email, PRIEST_MESSAGES.loginEmailInvalid),
      password: z.string(),
      confirmPassword: z.string(),
      isLocked: z.boolean(),
      isActive: z.boolean(),
      notes: optionalText(PRIEST_FIELD_LIMITS.notes, PRIEST_MESSAGES.notesTooLong, PRIEST_MESSAGES.notesHtml),
      sacrament: sacramentSchema,
      education: z.array(educationRowSchemaShape),
      formation: z.array(formationRowSchemaShape),
    })
    .superRefine((v, ctx) => {
      if (isNew && v.roleId === '') ctx.addIssue({ code: 'custom', path: ['roleId'], message: PRIEST_MESSAGES.roleRequired })
      if (!v.mailingSameAsAddress) {
        if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: PRIEST_MESSAGES.mailingAddressLine1Required })
        if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: PRIEST_MESSAGES.mailingCityRequired })
        if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: PRIEST_MESSAGES.mailingCountryRequired })
        if (v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: PRIEST_MESSAGES.mailingStateRequired })
        if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: PRIEST_MESSAGES.mailingZipRequired })
        else if (!ZIP_PATTERN.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: PRIEST_MESSAGES.mailingZipInvalid })
        else if (!isPossibleZipCode(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: PRIEST_MESSAGES.zipImpossible })
      }
      if (v.hasPortalAccess) {
        if (v.loginEmail === '') ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: PRIEST_MESSAGES.loginEmailRequired })
        else if (!z.email().safeParse(v.loginEmail).success) ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: PRIEST_MESSAGES.loginEmailInvalid })
        if (isNew && v.password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: PRIEST_MESSAGES.passwordRequired })
      }
      if (v.password !== '' && (v.password.length < PRIEST_FIELD_LIMITS.passwordMin || v.password.length > PRIEST_FIELD_LIMITS.passwordMax)) ctx.addIssue({ code: 'custom', path: ['password'], message: PRIEST_MESSAGES.passwordLength })
      else if (v.password !== '' && !PASSWORD_STRENGTH_PATTERN.test(v.password)) ctx.addIssue({ code: 'custom', path: ['password'], message: PRIEST_MESSAGES.passwordWeak })
      if (v.password !== v.confirmPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: PRIEST_MESSAGES.passwordMismatch })
      const dated = [['baptismDate', v.sacrament.baptismDate], ['eucharistDate', v.sacrament.eucharistDate], ['confirmationDate', v.sacrament.confirmationDate], ['ordinationDate', v.sacrament.ordinationDate], ['anointingDate', v.sacrament.anointingDate]] as const
      for (const [name, value] of dated) {
        if (value !== '' && isFutureIsoDate(value)) ctx.addIssue({ code: 'custom', path: ['sacrament', name], message: PRIEST_MESSAGES.sacramentDateFuture })
      }
      const chain = [v.sacrament.baptismDate, v.sacrament.eucharistDate, v.sacrament.confirmationDate, v.sacrament.ordinationDate].filter((value) => value !== '')
      if (chain.some((value, index) => { const previous = chain[index - 1]; return previous !== undefined && value < previous })) ctx.addIssue({ code: 'custom', path: ['sacrament', 'baptismDate'], message: PRIEST_MESSAGES.sacramentDateOrder })
    })

/** Whether the text is a four-digit year from 1900 up to this year. */
const isYearInRange = (value: string): boolean => {
  const year = toPositiveInt(value)
  const thisYear = toPositiveInt(todayIsoDate().slice(0, 4))
  return /^\d{4}$/.test(value) && year !== undefined && thisYear !== undefined && year >= PRIEST_FIELD_LIMITS.earliestYear && year <= thisYear
}

/** The schema of the education dialog; `programRequired` is true for a level above 3 (the form works it out from the level list). */
export const educationRowSchema = (programRequired: boolean) =>
  z.object({
    educationLevelId: z.string().min(1, PRIEST_MESSAGES.educationLevelRequired),
    educationProgramId: z.string(),
    institution: z.string().trim().min(1, PRIEST_MESSAGES.institutionRequired).max(PRIEST_FIELD_LIMITS.institution, PRIEST_MESSAGES.institutionTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.institutionHtml),
    yearOfPassing: z.string().min(1, PRIEST_MESSAGES.yearRequired).refine((value) => isYearInRange(value), PRIEST_MESSAGES.yearInvalid),
    notes: optionalText(PRIEST_FIELD_LIMITS.educationNotes, PRIEST_MESSAGES.educationNotesTooLong, PRIEST_MESSAGES.educationNotesHtml),
  }).superRefine((v, ctx) => {
    if (programRequired && v.educationProgramId === '') ctx.addIssue({ code: 'custom', path: ['educationProgramId'], message: PRIEST_MESSAGES.educationProgramRequired })
  })

/** The schema of the formation dialog: stage, institution, head and both dates are required; the dates are not in the future and the end is not before the start. */
export const formationRowSchema = z
  .object({
    formationStageId: z.string().min(1, PRIEST_MESSAGES.stageRequired),
    institution: z.string().trim().min(1, PRIEST_MESSAGES.institutionRequired).max(PRIEST_FIELD_LIMITS.institution, PRIEST_MESSAGES.institutionTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.institutionHtml),
    head: z.string().trim().min(1, PRIEST_MESSAGES.headRequired).max(PRIEST_FIELD_LIMITS.head, PRIEST_MESSAGES.headTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.headHtml),
    dateFrom: z.string().min(1, PRIEST_MESSAGES.dateFromRequired).refine((value) => !isFutureIsoDate(value), PRIEST_MESSAGES.dateInFuture),
    dateTo: z.string().min(1, PRIEST_MESSAGES.dateToRequired).refine((value) => !isFutureIsoDate(value), PRIEST_MESSAGES.dateInFuture),
    place: z.string().trim().max(PRIEST_FIELD_LIMITS.formationPlace, PRIEST_MESSAGES.placeTooLong).refine((value) => !containsHtmlTag(value), PRIEST_MESSAGES.placeHtml),
  })
  .superRefine((v, ctx) => {
    if (v.dateFrom !== '' && v.dateTo !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: PRIEST_MESSAGES.datesOrder })
  })

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen photo or signature (none chosen, empty, not a PNG or JPEG, larger than 1 MB), or `undefined` when it is acceptable. The API checks the content too. */
export const validatePriestImage = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = PRIEST_FILE_LIMITS.extensions
  if (!file) return PRIEST_MESSAGES.imageRequired
  if (!allowed.includes(extensionOf(file.name))) return PRIEST_MESSAGES.imageType
  if (file.size === 0) return PRIEST_MESSAGES.imageEmpty
  if (file.size > megabytesToBytes(PRIEST_FILE_LIMITS.maxSizeMb)) return PRIEST_MESSAGES.imageSize
  return undefined
}
