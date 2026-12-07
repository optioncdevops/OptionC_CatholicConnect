import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'

/**
 * The column sizes of Parish.Staff, dbo.UserDetails and Parish.UserProfile and the rules of the API validators (`StaffLimits`, `ProfileLimits`,
 * `StaffDTOValidator`, `StaffUpdateDTOValidator`, `ContactDTOValidator`); the API is authoritative.
 */
export const STAFF_FIELD_LIMITS = Object.freeze({
  code: 20, name: 100, email: 255, phone: 20, phoneMinDigits: 10, passwordMin: 8, passwordMax: 40, address: 150, city: 50, zip: 20, maxRoles: 20,
} as const)

/** The photo rules of the API validator (PNG or JPEG, at most 1 MB); the API checks the file signature again. */
export const STAFF_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The signature rules of the API validator (the same image rules as the photo: PNG or JPEG, at most 1 MB); the API checks the file signature again. */
export const STAFF_SIGNATURE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The column sizes of Parish.StaffNote and the rules of the API validator (`StaffNoteLimits`, `StaffNoteDTOValidator`); the API is authoritative. */
export const STAFF_NOTE_FIELD_LIMITS = Object.freeze({ title: 100, notes: 4000 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const STAFF_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const STAFF_MESSAGES = Object.freeze({
  codeRequired: 'Staff Id Is Required.',
  codeTooLong: 'Staff Id Must Be 20 Characters Or Fewer.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  personNameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  genderRequired: 'Gender Is Required.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  bloodGroupRequired: 'Blood Group Is Required.',
  primaryRoleRequired: 'Primary Role Is Required.',
  tooManyRoles: 'Select At Most 20 Roles.',
  emailInvalid: 'Enter A Valid Email Address.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 150 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 50 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 20 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  loginEmailRequired: 'Sign-In Email And Password Are Required For Sign-In Access.',
  loginEmailInvalid: 'Enter A Valid Sign-In Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
  photoTooLarge: 'Photo Must Be 1 MB Or Smaller.',
  photoInvalidType: 'Photo Must Be A PNG Or JPEG Image.',
  signatureTooLarge: 'Signature Must Be 1 MB Or Smaller.',
  signatureInvalidType: 'Signature Must Be A PNG Or JPEG Image.',
  noteDateRequired: 'Date Is Required.',
  noteRequired: 'Note Is Required.',
  noteTitleTooLong: 'Title Must Be 100 Characters Or Fewer.',
  noteTooLong: 'Note Must Be 4000 Characters Or Fewer.',
} as const)

/** The hint of the password field. */
export const STAFF_PASSWORD_HINT = `Use ${String(STAFF_FIELD_LIMITS.passwordMin)} to ${String(STAFF_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** A password holds an upper-case letter, a lower-case letter, a digit and a character that is none of those (the portal's policy, `MemberLimits.PasswordPattern`). */
export const STAFF_PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

const validPhone = (value: string): boolean => PHONE_PATTERN.test(value)
const validPassword = (value: string): boolean => value.length >= STAFF_FIELD_LIMITS.passwordMin && value.length <= STAFF_FIELD_LIMITS.passwordMax && STAFF_PASSWORD_PATTERN.test(value)
const validEmail = (value: string): boolean => value.length <= STAFF_FIELD_LIMITS.email && z.email().safeParse(value).success

/** The photo of the upload control: PNG or JPEG by extension and at most 1 MB (the API checks the file signature again); `undefined` when the file is fine. */
export const validateStaffPhoto = (file: File): string | undefined => {
  const extension = file.name.split('.').pop()?.toLowerCase() ?? ''
  if (!(STAFF_FILE_LIMITS.extensions as readonly string[]).includes(extension)) return STAFF_MESSAGES.photoInvalidType
  if (file.size > megabytesToBytes(STAFF_FILE_LIMITS.maxSizeMb)) return STAFF_MESSAGES.photoTooLarge
  return undefined
}

/** The signature of its upload control: PNG or JPEG by extension and at most 1 MB (the API checks the file signature again); `undefined` when the file is fine. */
export const validateStaffSignature = (file: File): string | undefined => {
  const extension = file.name.split('.').pop()?.toLowerCase() ?? ''
  if (!(STAFF_SIGNATURE_LIMITS.extensions as readonly string[]).includes(extension)) return STAFF_MESSAGES.signatureInvalidType
  if (file.size > megabytesToBytes(STAFF_SIGNATURE_LIMITS.maxSizeMb)) return STAFF_MESSAGES.signatureTooLarge
  return undefined
}

const address = () => z.string().trim().max(STAFF_FIELD_LIMITS.address, STAFF_MESSAGES.addressTooLong)
const city = () => z.string().trim().max(STAFF_FIELD_LIMITS.city, STAFF_MESSAGES.cityTooLong)
const zip = () => z.string().trim().max(STAFF_FIELD_LIMITS.zip, STAFF_MESSAGES.zipTooLong)

/**
 * The schema of the staff form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish does not
 * generate codes (the field is then shown); `passwordRequired` is true on an add (an edit keeps the current password when the field is empty);
 * `stateRequired(countryId)` says whether the chosen country has states (from the options the API sent). The server checks everything again, and
 * also which roles the signed-in user may give, the mission parish, and that the code and the sign-in e-mail are free.
 */
export const staffSchema = (codeRequired: boolean, passwordRequired: boolean, stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      code: z.string().trim().max(STAFF_FIELD_LIMITS.code, STAFF_MESSAGES.codeTooLong),
      prefixId: z.string(),
      firstName: z.string().trim().min(1, STAFF_MESSAGES.firstNameRequired).max(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.personNameTooLong),
      middleName: z.string().trim().max(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.personNameTooLong),
      lastName: z.string().trim().min(1, STAFF_MESSAGES.lastNameRequired).max(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.personNameTooLong),
      gender: z.string().min(1, STAFF_MESSAGES.genderRequired),
      dateOfBirth: z.string().min(1, STAFF_MESSAGES.dateOfBirthRequired),
      bloodGroupId: z.string().min(1, STAFF_MESSAGES.bloodGroupRequired),
      missionParishId: z.string(),
      primaryRoleId: z.string().min(1, STAFF_MESSAGES.primaryRoleRequired),
      roleIds: z.array(z.string()).max(STAFF_FIELD_LIMITS.maxRoles, STAFF_MESSAGES.tooManyRoles),
      email: z.string().trim().refine((value) => value === '' || validEmail(value), STAFF_MESSAGES.emailInvalid),
      mobile: z.string().trim().min(1, STAFF_MESSAGES.mobileRequired).refine(validPhone, STAFF_MESSAGES.mobileInvalid),
      mailingAddressLine1: address().min(1, STAFF_MESSAGES.address1Required),
      mailingAddressLine2: address(),
      mailingCity: city().min(1, STAFF_MESSAGES.cityRequired),
      mailingStateId: z.string(),
      mailingCountryId: z.string().min(1, STAFF_MESSAGES.countryRequired),
      mailingZipCode: zip().min(1, STAFF_MESSAGES.zipRequired),
      isPhysicalSameAsMailing: z.boolean(),
      physicalAddressLine1: address(),
      physicalAddressLine2: address(),
      physicalCity: city(),
      physicalStateId: z.string(),
      physicalCountryId: z.string(),
      physicalZipCode: zip(),
      loginEmail: z.string().trim().min(1, STAFF_MESSAGES.loginEmailRequired).refine(validEmail, STAFF_MESSAGES.loginEmailInvalid),
      password: z.string(),
      confirmPassword: z.string(),
      isActive: z.boolean(),
      isLocked: z.boolean(),
      photo: z.array(z.instanceof(File)),
      removePhoto: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: STAFF_MESSAGES.codeRequired })
      if (isFutureIsoDate(v.dateOfBirth)) ctx.addIssue({ code: 'custom', path: ['dateOfBirth'], message: STAFF_MESSAGES.dateOfBirthInFuture })
      const photoError = v.photo[0] ? validateStaffPhoto(v.photo[0]) : undefined
      if (photoError) ctx.addIssue({ code: 'custom', path: ['photo'], message: photoError })
      if (passwordRequired && v.password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: STAFF_MESSAGES.passwordRequired })
      if (v.password !== '') {
        if (!validPassword(v.password)) ctx.addIssue({ code: 'custom', path: ['password'], message: STAFF_MESSAGES.passwordInvalid })
        if (v.confirmPassword !== v.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: STAFF_MESSAGES.confirmPasswordMismatch })
      }
      if (v.mailingCountryId !== '' && stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: STAFF_MESSAGES.stateRequired })
      if (v.mailingCountryId === STAFF_UNITED_STATES_ID && v.mailingZipCode !== '' && !UNITED_STATES_ZIP.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: STAFF_MESSAGES.zipInvalidUnitedStates })
      if (v.isPhysicalSameAsMailing) return
      if (v.physicalAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['physicalAddressLine1'], message: STAFF_MESSAGES.address1Required })
      if (v.physicalCity === '') ctx.addIssue({ code: 'custom', path: ['physicalCity'], message: STAFF_MESSAGES.cityRequired })
      if (v.physicalCountryId === '') ctx.addIssue({ code: 'custom', path: ['physicalCountryId'], message: STAFF_MESSAGES.countryRequired })
      else if (stateRequired(v.physicalCountryId) && v.physicalStateId === '') ctx.addIssue({ code: 'custom', path: ['physicalStateId'], message: STAFF_MESSAGES.stateRequired })
      if (v.physicalZipCode === '') ctx.addIssue({ code: 'custom', path: ['physicalZipCode'], message: STAFF_MESSAGES.zipRequired })
      else if (v.physicalCountryId === STAFF_UNITED_STATES_ID && !UNITED_STATES_ZIP.test(v.physicalZipCode)) ctx.addIssue({ code: 'custom', path: ['physicalZipCode'], message: STAFF_MESSAGES.zipInvalidUnitedStates })
    })

/** The schema of the note dialog: the date, the title length and the text. The server checks the staff member and the duplicate rule again. */
export const staffNoteSchema = () =>
  z.object({
    noteDate: z.string().min(1, STAFF_MESSAGES.noteDateRequired),
    title: z.string().trim().max(STAFF_NOTE_FIELD_LIMITS.title, STAFF_MESSAGES.noteTitleTooLong),
    notes: z.string().trim().min(1, STAFF_MESSAGES.noteRequired).max(STAFF_NOTE_FIELD_LIMITS.notes, STAFF_MESSAGES.noteTooLong),
  })
