import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** Column sizes of dbo.UserDetails as the API checks them (`DonorLimits.cs`, the API's profile validators); the API validator is authoritative. */
export const DONOR_FIELD_LIMITS = Object.freeze({
  firstName: 50,
  lastName: 50,
  email: 50,
  phoneDigits: 10,
  address: 100,
  city: 50,
  zipCode: 10,
  educationLevel: 200,
  collegeAttended: 200,
  highSchoolAttended: 100,
  occupation: 200,
  interests: 200,
  passwordMin: 8,
  passwordMax: 50,
} as const)

/** The photo the API accepts (`Donor/UploadPhoto`, `Profile/UploadPhoto`: PNG, JPG or GIF, at most 1 MB; the server also checks the content). */
export const DONOR_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg', 'gif'] } as const)

/** The genders the API accepts (1 Male, 2 Female, 3 Others). */
export const DONOR_GENDER_IDS = Object.freeze(['1', '2', '3'] as const)

/** The special characters a password must contain one of. */
export const DONOR_PASSWORD_SPECIALS = '!@#$%&'

/** The texts of the forms: the API's own texts, Title Case sentences that name the field. */
export const DONOR_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: `First Name Must Be At Most ${String(DONOR_FIELD_LIMITS.firstName)} Characters.`,
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: `Last Name Must Be At Most ${String(DONOR_FIELD_LIMITS.lastName)} Characters.`,
  emailRequired: 'Email Is Required.',
  emailTooLong: `Email Must Be At Most ${String(DONOR_FIELD_LIMITS.email)} Characters.`,
  emailInvalid: 'Enter A Valid Email Address.',
  phoneRequired: 'Phone Number Is Required.',
  phoneInvalid: `Phone Number Must Be ${String(DONOR_FIELD_LIMITS.phoneDigits)} Digits.`,
  homeInvalid: `Home Number Must Be ${String(DONOR_FIELD_LIMITS.phoneDigits)} Digits.`,
  workInvalid: `Work Number Must Be ${String(DONOR_FIELD_LIMITS.phoneDigits)} Digits.`,
  genderInvalid: 'Select A Valid Gender.',
  dateOfBirthFuture: 'Date Of Birth Must Be In The Past.',
  addressTooLong: `Address Must Be At Most ${String(DONOR_FIELD_LIMITS.address)} Characters.`,
  cityTooLong: `City Must Be At Most ${String(DONOR_FIELD_LIMITS.city)} Characters.`,
  zipInvalid: 'Zip Code Must Be 5 Digits Or In The Format Of Zip+4.',
  educationLevelTooLong: `Education Level Must Be At Most ${String(DONOR_FIELD_LIMITS.educationLevel)} Characters.`,
  collegeAttendedTooLong: `College Attended Must Be At Most ${String(DONOR_FIELD_LIMITS.collegeAttended)} Characters.`,
  highSchoolAttendedTooLong: `High School Attended Must Be At Most ${String(DONOR_FIELD_LIMITS.highSchoolAttended)} Characters.`,
  occupationTooLong: `Occupation Must Be At Most ${String(DONOR_FIELD_LIMITS.occupation)} Characters.`,
  interestsTooLong: `Interests Must Be At Most ${String(DONOR_FIELD_LIMITS.interests)} Characters.`,
  passwordRequired: 'Password Is Required.',
  newPasswordRequired: 'New Password Is Required.',
  passwordTooShort: `Password Must Be At Least ${String(DONOR_FIELD_LIMITS.passwordMin)} Characters.`,
  passwordTooLong: `Password Must Be At Most ${String(DONOR_FIELD_LIMITS.passwordMax)} Characters.`,
  passwordWeak: `Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Number And One Of ${DONOR_PASSWORD_SPECIALS}.`,
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
  photoType: 'Upload A PNG, JPG Or GIF Image.',
  photoTooLarge: `Image Must Be At Most ${String(DONOR_FILE_LIMITS.maxSizeMb)} MB.`,
  dateRangeInvalid: 'End Date Cannot Be Less Than Start Date.',
} as const)

/** The hint under a password the Admin types. */
export const DONOR_PASSWORD_HINT = `Use ${String(DONOR_FIELD_LIMITS.passwordMin)} to ${String(DONOR_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a number and one of ${DONOR_PASSWORD_SPECIALS}.`

const ZIP = /^\d{5}(-\d{4})?$/
const TEN_DIGITS = /^\d{10}$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[!@#$%&]/

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen photo (its type or its size), or `undefined` when the file is acceptable. */
export const validateDonorPhoto = (file: File): string | undefined => {
  if (!DONOR_FILE_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return DONOR_MESSAGES.photoType
  if (file.size > megabytesToBytes(DONOR_FILE_LIMITS.maxSizeMb)) return DONOR_MESSAGES.photoTooLarge
  return undefined
}

/** The problem with a password the Admin types (required, length, strength), or `undefined` when it is acceptable. */
export const passwordProblem = (password: string, requiredMessage: string): string | undefined => {
  if (password === '') return requiredMessage
  if (password.length < DONOR_FIELD_LIMITS.passwordMin) return DONOR_MESSAGES.passwordTooShort
  if (password.length > DONOR_FIELD_LIMITS.passwordMax) return DONOR_MESSAGES.passwordTooLong
  if (!(PASSWORD_UPPER.test(password) && PASSWORD_LOWER.test(password) && PASSWORD_DIGIT.test(password) && PASSWORD_SPECIAL.test(password))) return DONOR_MESSAGES.passwordWeak
  return undefined
}

/** True when the join-date filter of the donor list is a valid range (either end may be empty). */
export const isValidDateRange = (from: string, to: string): boolean => from === '' || to === '' || to >= from

const requiredText = (required: string, tooLong: string, max: number) => z.string().trim().min(1, required).max(max, tooLong)
const optionalText = (tooLong: string, max: number) => z.string().trim().max(max, tooLong)
const optionalDigits = (invalid: string) => z.string().refine((value) => value === '' || TEN_DIGITS.test(value), invalid)
const optionalZip = z.string().trim().refine((value) => value === '' || ZIP.test(value), DONOR_MESSAGES.zipInvalid)

/**
 * The schema of the profile form (Add Donor, Edit Donor, My Profile), a preview of the API validator with the same texts. `mode` `create` adds
 * the e-mail and the first password the Admin types (legacy: the Admin sets it); `edit` and `profile` leave both out (the e-mail cannot change).
 * `today` is `yyyy-MM-dd`, for the rule that a date of birth is in the past. The server stays authoritative (state and country ids against its lists).
 */
export const donorSchema = (mode: 'create' | 'edit' | 'profile', today: string) =>
  z
    .object({
      firstName: requiredText(DONOR_MESSAGES.firstNameRequired, DONOR_MESSAGES.firstNameTooLong, DONOR_FIELD_LIMITS.firstName),
      lastName: requiredText(DONOR_MESSAGES.lastNameRequired, DONOR_MESSAGES.lastNameTooLong, DONOR_FIELD_LIMITS.lastName),
      email: z.string(),
      gender: z.string().refine((value) => value === '' || DONOR_GENDER_IDS.some((id) => id === value), DONOR_MESSAGES.genderInvalid),
      phoneNumber: z.string().min(1, DONOR_MESSAGES.phoneRequired).regex(TEN_DIGITS, DONOR_MESSAGES.phoneInvalid),
      homeNumber: optionalDigits(DONOR_MESSAGES.homeInvalid),
      workNumber: optionalDigits(DONOR_MESSAGES.workInvalid),
      dateOfBirth: z.string().refine((value) => value === '' || value < today, DONOR_MESSAGES.dateOfBirthFuture),
      physicalAddress1: optionalText(DONOR_MESSAGES.addressTooLong, DONOR_FIELD_LIMITS.address),
      physicalAddress2: optionalText(DONOR_MESSAGES.addressTooLong, DONOR_FIELD_LIMITS.address),
      physicalCity: optionalText(DONOR_MESSAGES.cityTooLong, DONOR_FIELD_LIMITS.city),
      physicalState: z.string(),
      physicalZipCode: optionalZip,
      physicalCountry: z.string(),
      sameAsPhysicalAddress: z.boolean(),
      mailingAddress1: optionalText(DONOR_MESSAGES.addressTooLong, DONOR_FIELD_LIMITS.address),
      mailingAddress2: optionalText(DONOR_MESSAGES.addressTooLong, DONOR_FIELD_LIMITS.address),
      mailingCity: optionalText(DONOR_MESSAGES.cityTooLong, DONOR_FIELD_LIMITS.city),
      mailingState: z.string(),
      mailingZipCode: optionalZip,
      mailingCountry: z.string(),
      educationLevel: optionalText(DONOR_MESSAGES.educationLevelTooLong, DONOR_FIELD_LIMITS.educationLevel),
      collegeAttended: optionalText(DONOR_MESSAGES.collegeAttendedTooLong, DONOR_FIELD_LIMITS.collegeAttended),
      highSchoolAttended: optionalText(DONOR_MESSAGES.highSchoolAttendedTooLong, DONOR_FIELD_LIMITS.highSchoolAttended),
      occupation: optionalText(DONOR_MESSAGES.occupationTooLong, DONOR_FIELD_LIMITS.occupation),
      interests: optionalText(DONOR_MESSAGES.interestsTooLong, DONOR_FIELD_LIMITS.interests),
      password: z.string(),
      confirmPassword: z.string(),
      photo: z.array(z.instanceof(File)).max(1),
    })
    .superRefine((values, ctx) => {
      const photoProblem = values.photo.map(validateDonorPhoto).find((problem) => problem !== undefined)
      if (photoProblem) ctx.addIssue({ code: 'custom', path: ['photo'], message: photoProblem })
      if (mode !== 'create') return
      const email = values.email.trim()
      if (email === '') ctx.addIssue({ code: 'custom', path: ['email'], message: DONOR_MESSAGES.emailRequired })
      else if (email.length > DONOR_FIELD_LIMITS.email) ctx.addIssue({ code: 'custom', path: ['email'], message: DONOR_MESSAGES.emailTooLong })
      else if (!z.email().safeParse(email).success) ctx.addIssue({ code: 'custom', path: ['email'], message: DONOR_MESSAGES.emailInvalid })
      const problem = passwordProblem(values.password, DONOR_MESSAGES.passwordRequired)
      if (problem) ctx.addIssue({ code: 'custom', path: ['password'], message: problem })
      if (values.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DONOR_MESSAGES.confirmPasswordRequired })
      else if (values.confirmPassword !== values.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DONOR_MESSAGES.confirmPasswordMismatch })
    })

/** The schema of the Set Password dialog (the Admin sets a donor's password; the API's `SetPassword` texts). */
export const donorPasswordSchema = z
  .object({ newPassword: z.string(), confirmPassword: z.string() })
  .superRefine((values, ctx) => {
    const problem = passwordProblem(values.newPassword, DONOR_MESSAGES.newPasswordRequired)
    if (problem) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: problem })
    if (values.confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DONOR_MESSAGES.confirmPasswordRequired })
    else if (values.confirmPassword !== values.newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: DONOR_MESSAGES.confirmPasswordMismatch })
  })

/** The workbook `DonorImport/Validate` accepts (`DonorImportLimits.cs`: .xlsx, at most 2 MB and 2,000 donors); the server also reads the content and the headers. */
export const DONOR_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 2000, extensions: ['xlsx'] } as const)

/** The gender letters of an import row (M Male, F Female, O Others; the server also reads Male, Female, Other(s) and 1 to 3). */
export const DONOR_IMPORT_GENDERS = Object.freeze(['M', 'F', 'O'] as const)

/** The texts of the import: the API's own texts, Title Case sentences that name the field. */
export const DONOR_IMPORT_MESSAGES = Object.freeze({
  fileRequired: 'Workbook Is Required.',
  fileType: 'Upload An Excel Workbook (.xlsx).',
  fileTooLarge: `Workbook Must Be At Most ${String(DONOR_IMPORT_LIMITS.maxSizeMb)} MB.`,
  genderRequired: 'Gender Is Required.',
  genderInvalid: 'Gender Must Be M, F Or O.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateInvalid: 'Enter A Valid Date (MM/DD/YYYY).',
  stateInvalid: 'Enter A Valid State Abbreviation (E.g. NY).',
  emailRepeated: 'This Email Is Already In Another Row.',
} as const)

/** A date of an import row as the server reads it (invariant culture): MM/dd/yyyy (or M/d/yyyy) text, or yyyy-MM-dd. The calendar check is the server's. */
const IMPORT_DATE = /^(?:(?:0?[1-9]|1[0-2])\/(?:0?[1-9]|[12]\d|3[01])\/\d{4}|\d{4}-(?:0[1-9]|1[0-2])-(?:0[1-9]|[12]\d|3[01]))$/

/** The problem with a chosen workbook (missing, type or size), or `undefined` when the file is acceptable. */
export const validateDonorImportFile = (file: File | undefined): string | undefined => {
  if (!file || file.size === 0) return DONOR_IMPORT_MESSAGES.fileRequired
  if (!DONOR_IMPORT_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return DONOR_IMPORT_MESSAGES.fileType
  if (file.size > megabytesToBytes(DONOR_IMPORT_LIMITS.maxSizeMb)) return DONOR_IMPORT_MESSAGES.fileTooLarge
  return undefined
}

/**
 * The schema of the Edit Row dialog of the import preview, a preview of the server's row rules with the same texts (PHASE.md 2.4): the required
 * columns, the column limits, the gender letters, the date format, 10-digit numbers, a known state code (`stateCodes`, from `Lookup/GetStates`)
 * and an e-mail that no other row of the file uses (`otherEmails`). The server checks every row again on Commit (dates in the past included).
 */
export const donorImportRowSchema = (stateCodes: readonly string[], otherEmails: readonly string[]) =>
  z
    .object({
      firstName: requiredText(DONOR_MESSAGES.firstNameRequired, DONOR_MESSAGES.firstNameTooLong, DONOR_FIELD_LIMITS.firstName),
      lastName: requiredText(DONOR_MESSAGES.lastNameRequired, DONOR_MESSAGES.lastNameTooLong, DONOR_FIELD_LIMITS.lastName),
      gender: z.string().min(1, DONOR_IMPORT_MESSAGES.genderRequired).refine((value) => DONOR_IMPORT_GENDERS.some((letter) => letter === value), DONOR_IMPORT_MESSAGES.genderInvalid),
      email: z.string().trim().min(1, DONOR_MESSAGES.emailRequired).max(DONOR_FIELD_LIMITS.email, DONOR_MESSAGES.emailTooLong).pipe(z.email(DONOR_MESSAGES.emailInvalid)),
      dateOfBirth: z.string().trim().min(1, DONOR_IMPORT_MESSAGES.dateOfBirthRequired).regex(IMPORT_DATE, DONOR_IMPORT_MESSAGES.dateInvalid),
      phoneNumber: z.string().min(1, DONOR_MESSAGES.phoneRequired).regex(TEN_DIGITS, DONOR_MESSAGES.phoneInvalid),
      joinDate: z.string().trim().refine((value) => value === '' || IMPORT_DATE.test(value), DONOR_IMPORT_MESSAGES.dateInvalid),
      physicalAddress1: optionalText(DONOR_MESSAGES.addressTooLong, DONOR_FIELD_LIMITS.address),
      physicalAddress2: optionalText(DONOR_MESSAGES.addressTooLong, DONOR_FIELD_LIMITS.address),
      physicalCity: optionalText(DONOR_MESSAGES.cityTooLong, DONOR_FIELD_LIMITS.city),
      physicalState: z.string().refine((value) => value === '' || stateCodes.includes(value), DONOR_IMPORT_MESSAGES.stateInvalid),
      physicalZipCode: optionalZip,
      homeNumber: optionalDigits(DONOR_MESSAGES.homeInvalid),
      workNumber: optionalDigits(DONOR_MESSAGES.workInvalid),
      educationLevel: optionalText(DONOR_MESSAGES.educationLevelTooLong, DONOR_FIELD_LIMITS.educationLevel),
      collegeAttended: optionalText(DONOR_MESSAGES.collegeAttendedTooLong, DONOR_FIELD_LIMITS.collegeAttended),
      highSchoolAttended: optionalText(DONOR_MESSAGES.highSchoolAttendedTooLong, DONOR_FIELD_LIMITS.highSchoolAttended),
      occupation: optionalText(DONOR_MESSAGES.occupationTooLong, DONOR_FIELD_LIMITS.occupation),
      interests: optionalText(DONOR_MESSAGES.interestsTooLong, DONOR_FIELD_LIMITS.interests),
    })
    .superRefine((values, ctx) => {
      const email = values.email.toLowerCase()
      if (otherEmails.some((other) => other.toLowerCase() === email)) ctx.addIssue({ code: 'custom', path: ['email'], message: DONOR_IMPORT_MESSAGES.emailRepeated })
    })
