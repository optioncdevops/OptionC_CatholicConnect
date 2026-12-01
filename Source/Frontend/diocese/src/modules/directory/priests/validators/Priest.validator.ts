import { z } from 'zod'
import { isFutureIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { toPositiveInt } from '@app/utilities/valueConvert'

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
  roleRequired: 'Role Is Required.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Is Too Long.',
  middleNameTooLong: 'Middle Name Is Too Long.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Is Too Long.',
  birthDateRequired: 'Date Of Birth Is Required.',
  birthDateFuture: 'Date Of Birth Cannot Be In The Future.',
  bloodGroupRequired: 'Blood Group Is Required.',
  designationRequired: 'Designation Is Required.',
  consecratorsTooLong: 'Consecrators Is Too Long.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  addressLine1Required: 'Address Line 1 Is Required.',
  addressLineTooLong: 'An Address Line Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Enter A Valid Zip Code.',
  mailingAddressLine1Required: 'Mailing Address Line 1 Is Required.',
  mailingCityRequired: 'Mailing City Is Required.',
  mailingCountryRequired: 'Mailing Country Is Required.',
  mailingStateRequired: 'Mailing State Is Required.',
  mailingZipRequired: 'Mailing Zip Code Is Required.',
  mailingZipInvalid: 'Enter A Valid Mailing Zip Code.',
  loginEmailRequired: 'User Name Is Required For Sign-In Access.',
  loginEmailInvalid: 'Enter A Valid User Name As An Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordLength: 'Password Must Be 8 To 40 Characters.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordMismatch: 'Password And Confirm Password Do Not Match.',
  sacramentTextTooLong: 'A Sacrament Text Is Too Long.',
  sacramentDateFuture: 'A Sacrament Date Cannot Be In The Future.',
  sacramentDateOrder: 'Sacrament Dates Must Follow The Order Baptism, Eucharist, Confirmation, Ordination.',
  educationLevelRequired: 'Education Level Is Required.',
  educationProgramRequired: 'Program Is Required For This Education Level.',
  institutionRequired: 'Institution Is Required.',
  institutionTooLong: 'Institution Is Too Long.',
  yearRequired: 'Year Of Passing Is Required.',
  yearInvalid: 'Year Of Passing Must Be Between 1900 And This Year.',
  stageRequired: 'Formation Stage Is Required.',
  headRequired: 'Head Of Institution Is Required.',
  headTooLong: 'Head Of Institution Is Too Long.',
  dateFromRequired: 'Date From Is Required.',
  dateToRequired: 'Date To Is Required.',
  dateInFuture: 'Formation Dates Cannot Be In The Future.',
  datesOrder: 'Date To Must Be On Or After Date From.',
  placeTooLong: 'Place Is Too Long.',
  imageRequired: 'An Image Is Required.',
  imageEmpty: 'The Image Is Empty.',
  imageType: 'An Image Must Be A PNG Or JPEG Image.',
  imageSize: 'An Image Must Be 1 MB Or Smaller.',
} as const)

const MOBILE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const PASSWORD_STRENGTH_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** An optional text of at most `max` characters. */
const optionalText = (max: number, message: string) => z.string().trim().max(max, message)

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
  baptismGodFather: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  baptismGodMother: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  baptismParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  baptismPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  baptismPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  eucharistDate: z.string(),
  eucharistParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  eucharistPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  eucharistPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  confirmationDate: z.string(),
  confirmationParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  confirmationPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  confirmationPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  ordinationDate: z.string(),
  ordinationParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  ordinationBishop: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  ordinationPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  anointingDate: z.string(),
  anointingPlace: optionalText(PRIEST_FIELD_LIMITS.anointingPlace, PRIEST_MESSAGES.sacramentTextTooLong),
  anointingParish: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  anointingPastor: optionalText(PRIEST_FIELD_LIMITS.sacramentPerson, PRIEST_MESSAGES.sacramentTextTooLong),
  burialPlace: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
  burialRites: optionalText(PRIEST_FIELD_LIMITS.sacramentText, PRIEST_MESSAGES.sacramentTextTooLong),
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
      firstName: z.string().trim().min(1, PRIEST_MESSAGES.firstNameRequired).max(PRIEST_FIELD_LIMITS.name, PRIEST_MESSAGES.firstNameTooLong),
      middleName: optionalText(PRIEST_FIELD_LIMITS.middleName, PRIEST_MESSAGES.middleNameTooLong),
      lastName: z.string().trim().min(1, PRIEST_MESSAGES.lastNameRequired).max(PRIEST_FIELD_LIMITS.name, PRIEST_MESSAGES.lastNameTooLong),
      birthDate: z.string().min(1, PRIEST_MESSAGES.birthDateRequired).refine((value) => !isFutureIsoDate(value), PRIEST_MESSAGES.birthDateFuture),
      bloodGroupId: z.string().min(1, PRIEST_MESSAGES.bloodGroupRequired),
      designationId: z.string().min(1, PRIEST_MESSAGES.designationRequired),
      consecrators: optionalText(PRIEST_FIELD_LIMITS.consecrators, PRIEST_MESSAGES.consecratorsTooLong),
      missionParishId: z.string(),
      mobile: z.string().trim().min(1, PRIEST_MESSAGES.mobileRequired).regex(MOBILE_PATTERN, PRIEST_MESSAGES.mobileInvalid),
      contactEmail: z.string().trim().min(1, PRIEST_MESSAGES.emailRequired).max(PRIEST_FIELD_LIMITS.email, PRIEST_MESSAGES.emailInvalid).pipe(z.email(PRIEST_MESSAGES.emailInvalid)),
      addressLine1: z.string().trim().min(1, PRIEST_MESSAGES.addressLine1Required).max(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong),
      addressLine2: optionalText(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong),
      city: z.string().trim().min(1, PRIEST_MESSAGES.cityRequired).max(PRIEST_FIELD_LIMITS.city, PRIEST_MESSAGES.cityTooLong),
      countryId: z.string().min(1, PRIEST_MESSAGES.countryRequired),
      stateId: z.string().min(1, PRIEST_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, PRIEST_MESSAGES.zipRequired).regex(ZIP_PATTERN, PRIEST_MESSAGES.zipInvalid),
      mailingSameAsAddress: z.boolean(),
      mailingAddressLine1: optionalText(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong),
      mailingAddressLine2: optionalText(PRIEST_FIELD_LIMITS.address, PRIEST_MESSAGES.addressLineTooLong),
      mailingCity: optionalText(PRIEST_FIELD_LIMITS.city, PRIEST_MESSAGES.cityTooLong),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim(),
      hasPortalAccess: z.boolean(),
      loginEmail: z.string().trim().max(PRIEST_FIELD_LIMITS.email, PRIEST_MESSAGES.loginEmailInvalid),
      password: z.string(),
      confirmPassword: z.string(),
      isLocked: z.boolean(),
      isActive: z.boolean(),
      notes: z.string(),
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
    institution: z.string().trim().min(1, PRIEST_MESSAGES.institutionRequired).max(PRIEST_FIELD_LIMITS.institution, PRIEST_MESSAGES.institutionTooLong),
    yearOfPassing: z.string().min(1, PRIEST_MESSAGES.yearRequired).refine((value) => isYearInRange(value), PRIEST_MESSAGES.yearInvalid),
    notes: z.string(),
  }).superRefine((v, ctx) => {
    if (programRequired && v.educationProgramId === '') ctx.addIssue({ code: 'custom', path: ['educationProgramId'], message: PRIEST_MESSAGES.educationProgramRequired })
  })

/** The schema of the formation dialog: stage, institution, head and both dates are required; the dates are not in the future and the end is not before the start. */
export const formationRowSchema = z
  .object({
    formationStageId: z.string().min(1, PRIEST_MESSAGES.stageRequired),
    institution: z.string().trim().min(1, PRIEST_MESSAGES.institutionRequired).max(PRIEST_FIELD_LIMITS.institution, PRIEST_MESSAGES.institutionTooLong),
    head: z.string().trim().min(1, PRIEST_MESSAGES.headRequired).max(PRIEST_FIELD_LIMITS.head, PRIEST_MESSAGES.headTooLong),
    dateFrom: z.string().min(1, PRIEST_MESSAGES.dateFromRequired).refine((value) => !isFutureIsoDate(value), PRIEST_MESSAGES.dateInFuture),
    dateTo: z.string().min(1, PRIEST_MESSAGES.dateToRequired).refine((value) => !isFutureIsoDate(value), PRIEST_MESSAGES.dateInFuture),
    place: z.string().trim().max(PRIEST_FIELD_LIMITS.formationPlace, PRIEST_MESSAGES.placeTooLong),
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
