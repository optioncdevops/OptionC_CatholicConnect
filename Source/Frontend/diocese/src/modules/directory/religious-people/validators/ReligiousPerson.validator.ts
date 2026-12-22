import { z } from 'zod'
import { isFutureIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { containsHtmlTag, isCityName, isNameText, isPossibleZipCode, isUsPhoneNumber } from '@app/utilities/textRules'
import type { ReligiousEducationFormRow, ReligiousFormationFormRow, ReligiousKind } from '../types/ReligiousPerson.types'

/**
 * The column sizes of dbo.ReligiousPerson, dbo.ReligiousPersonSacrament, dbo.ReligiousPersonEducation and dbo.ReligiousPersonFormation (script 072) and the
 * rules of the DPCommon validators (`ReligiousPersonLimits`, `ReligiousPersonBaseDTOValidator` and the row validators); the API is authoritative.
 */
export const RELIGIOUS_FIELD_LIMITS = Object.freeze({
  name: 100, email: 255, phone: 20, consecrators: 150, address: 255, city: 100, zip: 20, notes: 4000, passwordMin: 8, passwordMax: 40,
  sacramentName: 50, sacramentPlace: 150, anointingPlace: 100, institution: 200, headOfInstitution: 50, educationNotes: 1000, formationPlace: 150,
  earliestYear: 1900, maxGridRows: 30,
} as const)

/** The education levels above this one need a program (the legacy form asked for one above level 3). */
export const PROGRAM_REQUIRED_ABOVE_LEVEL = 3

/** The photo rules of the API validator (PNG or JPEG, at most 1 MB); the API checks the file signature again. */
export const RELIGIOUS_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The rules that depend on the page: a religious man or woman needs a parish and a blood group, a seminarian neither. */
export const RELIGIOUS_KIND_RULES: Readonly<Record<ReligiousKind, { parishRequired: boolean; bloodGroupRequired: boolean }>> = Object.freeze({
  men: { parishRequired: true, bloodGroupRequired: true },
  women: { parishRequired: true, bloodGroupRequired: true },
  seminarians: { parishRequired: false, bloodGroupRequired: false },
})

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const RELIGIOUS_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `DPCommonMessages`). */
export const RELIGIOUS_MESSAGES = Object.freeze({
  parishRequired: 'Parish Is Required.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  personNameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  bloodGroupRequired: 'Blood Group Is Required.',
  designationRequired: 'Designation Is Required.',
  consecratorsTooLong: 'Consecrators Must Be 150 Characters Or Fewer.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Valid Mobile Number, For Example (202) 555-0123.',
  faxInvalid: 'Enter A Fax Number As (999) 999-9999.',
  nameInvalid: 'A Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  consecratorsHtml: 'Consecrators Must Not Contain HTML Tags.',
  addressHtml: 'An Address Line Must Not Contain HTML Tags.',
  cityInvalid: 'City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  mailingCityInvalid: 'Mailing City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  sacramentNameHtml: 'A Name In The Sacrament Details Must Not Contain HTML Tags.',
  sacramentPlaceHtml: 'A Parish Or Place In The Sacrament Details Must Not Contain HTML Tags.',
  anointingPlaceHtml: 'An Anointing Place Or Parish Must Not Contain HTML Tags.',
  institutionHtml: 'Institution Must Not Contain HTML Tags.',
  educationNotesHtml: 'Education Notes Must Not Contain HTML Tags.',
  headOfInstitutionHtml: 'Head Of Institution Must Not Contain HTML Tags.',
  formationPlaceHtml: 'Place Must Not Contain HTML Tags.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  yearOfPassingRequired: 'Year Of Passing Is Required.',
  zipTooLong: 'Zip Code Must Be 20 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  zipImpossible: 'Enter A Valid Zip Code, For Example 45202.',
  notesTooLong: 'Notes Must Be 4000 Characters Or Fewer.',
  signInDataRequired: 'Sign-In Email And Password Are Required For Sign-In Access.',
  loginEmailInvalid: 'Enter A Valid Sign-In Email Address.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
  sacramentDateInFuture: 'A Sacrament Date Cannot Be In The Future.',
  sacramentNameTooLong: 'A Name In The Sacrament Details Must Be 50 Characters Or Fewer.',
  sacramentPlaceTooLong: 'A Parish Or Place In The Sacrament Details Must Be 150 Characters Or Fewer.',
  anointingPlaceTooLong: 'An Anointing Place Or Parish Must Be 100 Characters Or Fewer.',
  tooManyRows: 'The Education And Formation Lists Hold At Most 30 Rows Each.',
  educationLevelRequired: 'Education Level Is Required.',
  programRequired: 'Program Is Required For This Education Level.',
  institutionRequired: 'Institution Is Required.',
  institutionTooLong: 'Institution Must Be 200 Characters Or Fewer.',
  yearOfPassingInvalid: 'Year Of Passing Must Be Between 1900 And The Current Year.',
  educationNotesTooLong: 'Education Notes Must Be 1000 Characters Or Fewer.',
  formationStageRequired: 'Formation Stage Is Required.',
  headOfInstitutionRequired: 'Head Of Institution Is Required.',
  headOfInstitutionTooLong: 'Head Of Institution Must Be 50 Characters Or Fewer.',
  formationDatesRequired: 'Date From And Date To Are Required.',
  formationDateInFuture: 'A Formation Date Cannot Be In The Future.',
  formationDateOrder: 'Date To Cannot Be Before Date From.',
  formationPlaceTooLong: 'Place Must Be 150 Characters Or Fewer.',
  photoTooLarge: 'Photo Must Be 1 MB Or Smaller.',
  photoInvalidType: 'Photo Must Be A PNG Or JPEG Image.',
} as const)

/** The hint of the password field. */
export const RELIGIOUS_PASSWORD_HINT = `Use ${String(RELIGIOUS_FIELD_LIMITS.passwordMin)} to ${String(RELIGIOUS_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** The sacrament fields by kind of limit: the dates, the person names (50), the parishes and places (150) and the anointing place and parish (100). */
export const SACRAMENT_DATE_FIELDS = ['baptismDate', 'eucharistDate', 'reconciliationDate', 'confirmationDate', 'ordinationDate', 'anointingDate'] as const
export const SACRAMENT_NAME_FIELDS = [
  'baptismGodfather', 'baptismGodmother', 'baptismPastor', 'eucharistPastor', 'confirmationPastor', 'ordinationBishop', 'ordinationWitness1', 'ordinationWitness2', 'anointingPastor',
] as const
export const SACRAMENT_PLACE_FIELDS = [
  'baptismParish', 'baptismPlace', 'eucharistParish', 'eucharistPlace', 'confirmationParish', 'confirmationPlace', 'ordinationParish', 'ordinationPlace', 'burialPlace', 'burialRites',
] as const
export const SACRAMENT_ANOINTING_FIELDS = ['anointingPlace', 'anointingParish'] as const

/** The longest value of a sacrament text field, by its name. */
export const sacramentMaxLength = (name: string): number => {
  if ((SACRAMENT_NAME_FIELDS as readonly string[]).includes(name)) return RELIGIOUS_FIELD_LIMITS.sacramentName
  if ((SACRAMENT_ANOINTING_FIELDS as readonly string[]).includes(name)) return RELIGIOUS_FIELD_LIMITS.anointingPlace
  return RELIGIOUS_FIELD_LIMITS.sacramentPlace
}

/** A mobile or fax number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`; it must also be a possible US number. */
const MOBILE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** A password holds an upper-case letter, a lower-case letter, a digit and a character that is none of those (`ReligiousPersonLimits.PasswordPattern`). */
export const RELIGIOUS_PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

const validFax = (value: string): boolean => MOBILE_PATTERN.test(value) && isUsPhoneNumber(value)
const validMobile = (value: string): boolean => MOBILE_PATTERN.test(value) && isUsPhoneNumber(value)
const validPassword = (value: string): boolean => value.length >= RELIGIOUS_FIELD_LIMITS.passwordMin && value.length <= RELIGIOUS_FIELD_LIMITS.passwordMax && RELIGIOUS_PASSWORD_PATTERN.test(value)
const validEmail = (value: string): boolean => value.length <= RELIGIOUS_FIELD_LIMITS.email && z.email().safeParse(value).success

/** The current year (the latest year of passing). */
export const currentYear = (): number => toPositiveInt(todayIsoDate().slice(0, 4)) ?? RELIGIOUS_FIELD_LIMITS.earliestYear

/** The photo of the upload control: PNG or JPEG by extension and at most 1 MB (the API checks the file signature again); `undefined` when the file is fine. */
export const validateReligiousPhoto = (file: File): string | undefined => {
  const extension = file.name.split('.').pop()?.toLowerCase() ?? ''
  if (!(RELIGIOUS_FILE_LIMITS.extensions as readonly string[]).includes(extension)) return RELIGIOUS_MESSAGES.photoInvalidType
  if (file.size > megabytesToBytes(RELIGIOUS_FILE_LIMITS.maxSizeMb)) return RELIGIOUS_MESSAGES.photoTooLarge
  return undefined
}

const text = (max: number, message: string) => z.string().trim().max(max, message)

/** A plain text of at most `max` characters that carries no HTML tag (empty is allowed; a required field adds its own `min`). */
const plainText = (max: number, message: string, htmlMessage: string) => text(max, message).refine((value) => !containsHtmlTag(value), htmlMessage)

/**
 * The schema of the education dialog: the level, a program above level 3, the institution, the year of passing (1900 to this year) and the notes. The
 * server checks again that the level and the program exist and belong together.
 */
export const educationRowSchema = () =>
  z
    .object({
      educationLevelId: z.string().min(1, RELIGIOUS_MESSAGES.educationLevelRequired),
      educationLevelName: z.string(),
      educationProgramId: z.string(),
      educationProgramName: z.string(),
      institution: plainText(RELIGIOUS_FIELD_LIMITS.institution, RELIGIOUS_MESSAGES.institutionTooLong, RELIGIOUS_MESSAGES.institutionHtml).min(1, RELIGIOUS_MESSAGES.institutionRequired),
      yearOfPassing: z.string().min(1, RELIGIOUS_MESSAGES.yearOfPassingRequired).refine((value) => {
        const year = toPositiveInt(value)
        return /^\d{4}$/.test(value) && year !== undefined && year >= RELIGIOUS_FIELD_LIMITS.earliestYear && year <= currentYear()
      }, RELIGIOUS_MESSAGES.yearOfPassingInvalid),
      notes: plainText(RELIGIOUS_FIELD_LIMITS.educationNotes, RELIGIOUS_MESSAGES.educationNotesTooLong, RELIGIOUS_MESSAGES.educationNotesHtml),
    })
    .superRefine((v, ctx) => {
      if ((toPositiveInt(v.educationLevelId) ?? 0) > PROGRAM_REQUIRED_ABOVE_LEVEL && v.educationProgramId === '') ctx.addIssue({ code: 'custom', path: ['educationProgramId'], message: RELIGIOUS_MESSAGES.programRequired })
    })

/** The schema of the formation dialog: the stage, the institution, the head, both dates (not in the future, To not before From) and the place. */
export const formationRowSchema = () =>
  z
    .object({
      formationStageId: z.string().min(1, RELIGIOUS_MESSAGES.formationStageRequired),
      formationStageName: z.string(),
      institution: plainText(RELIGIOUS_FIELD_LIMITS.institution, RELIGIOUS_MESSAGES.institutionTooLong, RELIGIOUS_MESSAGES.institutionHtml).min(1, RELIGIOUS_MESSAGES.institutionRequired),
      headOfInstitution: plainText(RELIGIOUS_FIELD_LIMITS.headOfInstitution, RELIGIOUS_MESSAGES.headOfInstitutionTooLong, RELIGIOUS_MESSAGES.headOfInstitutionHtml).min(1, RELIGIOUS_MESSAGES.headOfInstitutionRequired),
      dateFrom: z.string().min(1, RELIGIOUS_MESSAGES.formationDatesRequired),
      dateTo: z.string().min(1, RELIGIOUS_MESSAGES.formationDatesRequired),
      place: plainText(RELIGIOUS_FIELD_LIMITS.formationPlace, RELIGIOUS_MESSAGES.formationPlaceTooLong, RELIGIOUS_MESSAGES.formationPlaceHtml),
    })
    .superRefine((v, ctx) => {
      if (isFutureIsoDate(v.dateFrom)) ctx.addIssue({ code: 'custom', path: ['dateFrom'], message: RELIGIOUS_MESSAGES.formationDateInFuture })
      if (isFutureIsoDate(v.dateTo)) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: RELIGIOUS_MESSAGES.formationDateInFuture })
      else if (v.dateFrom !== '' && v.dateTo !== '' && v.dateTo < v.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: RELIGIOUS_MESSAGES.formationDateOrder })
    })

const sacramentShape = () => ({
  ...Object.fromEntries(SACRAMENT_DATE_FIELDS.map((name) => [name, z.string()])),
  ...Object.fromEntries(SACRAMENT_NAME_FIELDS.map((name) => [name, plainText(RELIGIOUS_FIELD_LIMITS.sacramentName, RELIGIOUS_MESSAGES.sacramentNameTooLong, RELIGIOUS_MESSAGES.sacramentNameHtml)])),
  ...Object.fromEntries(SACRAMENT_PLACE_FIELDS.map((name) => [name, plainText(RELIGIOUS_FIELD_LIMITS.sacramentPlace, RELIGIOUS_MESSAGES.sacramentPlaceTooLong, RELIGIOUS_MESSAGES.sacramentPlaceHtml)])),
  ...Object.fromEntries(SACRAMENT_ANOINTING_FIELDS.map((name) => [name, plainText(RELIGIOUS_FIELD_LIMITS.anointingPlace, RELIGIOUS_MESSAGES.anointingPlaceTooLong, RELIGIOUS_MESSAGES.anointingPlaceHtml)])),
}) as Record<(typeof SACRAMENT_DATE_FIELDS)[number] | (typeof SACRAMENT_NAME_FIELDS)[number] | (typeof SACRAMENT_PLACE_FIELDS)[number] | (typeof SACRAMENT_ANOINTING_FIELDS)[number], z.ZodString>

const address = () => plainText(RELIGIOUS_FIELD_LIMITS.address, RELIGIOUS_MESSAGES.addressTooLong, RELIGIOUS_MESSAGES.addressHtml)
const city = (invalidMessage: string) => text(RELIGIOUS_FIELD_LIMITS.city, RELIGIOUS_MESSAGES.cityTooLong).refine(isCityName, invalidMessage)
const zip = () => text(RELIGIOUS_FIELD_LIMITS.zip, RELIGIOUS_MESSAGES.zipTooLong)

/** What the person schema needs to know besides the values. */
export interface ReligiousSchemaContext {
  kind: ReligiousKind
  /** True in the Diocese portal, where the parish is chosen on the form (the Parish portal always saves its own parish). */
  choosesParish: boolean
  /** True on an add with sign-in access (an edit keeps the current password when the field is empty; the API refuses a new account without one). */
  passwordRequired: boolean
  /** Whether the chosen country has states (from the options the API sent). */
  stateRequired: (countryId: string) => boolean
}

/**
 * The schema of the person form: a preview of the DPCommon validators with the same texts. The server checks everything again, and also the parish and
 * mission parish of the scope, the designation and formation stages of the type, the states against the countries and that the e-mails are free.
 */
export const religiousPersonSchema = ({ kind, choosesParish, passwordRequired, stateRequired }: ReligiousSchemaContext) =>
  z
    .object({
      ...sacramentShape(),
      parishId: z.string(),
      missionParishId: z.string(),
      prefixId: z.string(),
      firstName: text(RELIGIOUS_FIELD_LIMITS.name, RELIGIOUS_MESSAGES.personNameTooLong).refine(isNameText, RELIGIOUS_MESSAGES.nameInvalid).min(1, RELIGIOUS_MESSAGES.firstNameRequired),
      middleName: text(RELIGIOUS_FIELD_LIMITS.name, RELIGIOUS_MESSAGES.personNameTooLong).refine(isNameText, RELIGIOUS_MESSAGES.nameInvalid),
      lastName: text(RELIGIOUS_FIELD_LIMITS.name, RELIGIOUS_MESSAGES.personNameTooLong).refine(isNameText, RELIGIOUS_MESSAGES.nameInvalid).min(1, RELIGIOUS_MESSAGES.lastNameRequired),
      dateOfBirth: z.string().min(1, RELIGIOUS_MESSAGES.dateOfBirthRequired),
      bloodGroupId: z.string(),
      designationId: z.string().min(1, RELIGIOUS_MESSAGES.designationRequired),
      consecrators: plainText(RELIGIOUS_FIELD_LIMITS.consecrators, RELIGIOUS_MESSAGES.consecratorsTooLong, RELIGIOUS_MESSAGES.consecratorsHtml),
      mobile: z.string().trim().min(1, RELIGIOUS_MESSAGES.mobileRequired).refine(validMobile, RELIGIOUS_MESSAGES.mobileInvalid),
      email: z.string().trim().min(1, RELIGIOUS_MESSAGES.emailRequired).refine(validEmail, RELIGIOUS_MESSAGES.emailInvalid),
      fax: z.string().trim().refine((value) => value === '' || validFax(value), RELIGIOUS_MESSAGES.faxInvalid),
      addressLine1: address().min(1, RELIGIOUS_MESSAGES.address1Required),
      addressLine2: address(),
      city: city(RELIGIOUS_MESSAGES.cityInvalid).min(1, RELIGIOUS_MESSAGES.cityRequired),
      stateId: z.string(),
      countryId: z.string().min(1, RELIGIOUS_MESSAGES.countryRequired),
      zipCode: zip().min(1, RELIGIOUS_MESSAGES.zipRequired),
      isMailingSameAsPhysical: z.boolean(),
      mailingAddressLine1: address(),
      mailingAddressLine2: address(),
      mailingCity: city(RELIGIOUS_MESSAGES.mailingCityInvalid),
      mailingStateId: z.string(),
      mailingCountryId: z.string(),
      mailingZipCode: zip(),
      mailingFax: z.string().trim(),
      notes: text(RELIGIOUS_FIELD_LIMITS.notes, RELIGIOUS_MESSAGES.notesTooLong),
      hasPortalAccess: z.boolean(),
      loginEmail: z.string().trim().refine((value) => value === '' || validEmail(value), RELIGIOUS_MESSAGES.loginEmailInvalid),
      password: z.string(),
      confirmPassword: z.string(),
      isActive: z.boolean(),
      isLocked: z.boolean(),
      educations: z.array(z.custom<ReligiousEducationFormRow>()).max(RELIGIOUS_FIELD_LIMITS.maxGridRows, RELIGIOUS_MESSAGES.tooManyRows),
      formations: z.array(z.custom<ReligiousFormationFormRow>()).max(RELIGIOUS_FIELD_LIMITS.maxGridRows, RELIGIOUS_MESSAGES.tooManyRows),
    })
    .superRefine((v, ctx) => {
      const rules = RELIGIOUS_KIND_RULES[kind]
      if (choosesParish && rules.parishRequired && v.parishId === '') ctx.addIssue({ code: 'custom', path: ['parishId'], message: RELIGIOUS_MESSAGES.parishRequired })
      if (rules.bloodGroupRequired && v.bloodGroupId === '') ctx.addIssue({ code: 'custom', path: ['bloodGroupId'], message: RELIGIOUS_MESSAGES.bloodGroupRequired })
      if (isFutureIsoDate(v.dateOfBirth)) ctx.addIssue({ code: 'custom', path: ['dateOfBirth'], message: RELIGIOUS_MESSAGES.dateOfBirthInFuture })
      for (const name of SACRAMENT_DATE_FIELDS) {
        if (isFutureIsoDate(v[name])) ctx.addIssue({ code: 'custom', path: [name], message: RELIGIOUS_MESSAGES.sacramentDateInFuture })
      }
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: RELIGIOUS_MESSAGES.stateRequired })
      if (v.zipCode !== '' && !UNITED_STATES_ZIP.test(v.zipCode)) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: RELIGIOUS_MESSAGES.zipInvalidUnitedStates })
      else if (!isPossibleZipCode(v.zipCode)) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: RELIGIOUS_MESSAGES.zipImpossible })
      if (v.hasPortalAccess && v.loginEmail === '') ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: RELIGIOUS_MESSAGES.signInDataRequired })
      if (v.hasPortalAccess && passwordRequired && v.password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: RELIGIOUS_MESSAGES.signInDataRequired })
      if (v.password !== '') {
        if (!validPassword(v.password)) ctx.addIssue({ code: 'custom', path: ['password'], message: RELIGIOUS_MESSAGES.passwordInvalid })
        if (v.confirmPassword !== v.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: RELIGIOUS_MESSAGES.confirmPasswordMismatch })
      }
      if (v.isMailingSameAsPhysical) return
      if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: RELIGIOUS_MESSAGES.address1Required })
      if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: RELIGIOUS_MESSAGES.cityRequired })
      if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: RELIGIOUS_MESSAGES.countryRequired })
      else if (stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: RELIGIOUS_MESSAGES.stateRequired })
      if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: RELIGIOUS_MESSAGES.zipRequired })
      else if (!UNITED_STATES_ZIP.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: RELIGIOUS_MESSAGES.zipInvalidUnitedStates })
      else if (!isPossibleZipCode(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: RELIGIOUS_MESSAGES.zipImpossible })
      if (v.mailingFax !== '' && !validFax(v.mailingFax)) ctx.addIssue({ code: 'custom', path: ['mailingFax'], message: RELIGIOUS_MESSAGES.faxInvalid })
    })
