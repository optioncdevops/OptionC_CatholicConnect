import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** Column sizes of ParishAcutis.UserDetails; the API validator (`UserDTOValidator`, `UserUpdateDTOValidator`) is authoritative. */
export const USER_FIELD_LIMITS = Object.freeze({
  firstName: 100,
  middleName: 50,
  lastName: 100,
  phone: 20,
  phoneMinDigits: 10,
  address: 150,
  city: 50,
  zip: 20,
  email: 255,
  passwordMin: 8,
  passwordMax: 40,
} as const)

/** The photo the API accepts (`SaveUser` / `UpdateUser`: PNG or JPEG, at most 1 MB; the server also checks the content). */
export const USER_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const UNITED_STATES_ID = '1'

/** The values of the Gender radio group (0 male, 1 female). */
export const USER_GENDER_VALUES: readonly string[] = ['0', '1']

/** The texts of the form: Title Case sentences that name the field, the same as the API's where it has one. */
export const USER_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Is Too Long.',
  middleNameTooLong: 'Middle Name Is Too Long.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Is Too Long.',
  genderRequired: 'Gender Is Required.',
  homePhoneInvalid: 'Enter A Home Phone Number As (999) 999-9999.',
  cellPhoneRequired: 'Mobile Number Is Required.',
  cellPhoneInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  officePhoneRequired: 'Work Phone Is Required.',
  officePhoneInvalid: 'Enter A Work Phone Number As (999) 999-9999.',
  address1Required: 'Address Line 1 Is Required.',
  address1TooLong: 'Address Line 1 Is Too Long.',
  address2TooLong: 'Address Line 2 Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Is Too Long.',
  zipInvalid: 'Enter A Valid Zip Code.',
  emailRequired: 'Email Is Required.',
  emailTooLong: 'Email Is Too Long.',
  emailInvalid: 'Enter A Valid Email Address.',
  roleRequired: 'Role Is Required.',
  passwordRequired: 'Password Is Required.',
  passwordTooShort: `Password Must Be At Least ${String(USER_FIELD_LIMITS.passwordMin)} Characters.`,
  passwordTooLong: 'Password Is Too Long.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  newPasswordRequired: 'New Password Is Required.',
  confirmPasswordRequired: 'Confirm Password Is Required.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
  photoType: 'Photo Must Be A PNG Or JPEG Image.',
  photoTooLarge: `Photo Must Be ${String(USER_FILE_LIMITS.maxSizeMb)} MB Or Smaller.`,
} as const)

/** The hint under the password field of the add form. */
export const USER_PASSWORD_HINT = `${String(USER_FIELD_LIMITS.passwordMin)} to ${String(USER_FIELD_LIMITS.passwordMax)} characters with an upper-case letter, a lower-case letter, a digit and a special character.`

const US_ZIP = /^\d{5}(-\d{4})?$/
/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE = /^\(\d{3}\) \d{3}-\d{4}$/
const PASSWORD_UPPER = /[A-Z]/
const PASSWORD_LOWER = /[a-z]/
const PASSWORD_DIGIT = /\d/
const PASSWORD_SPECIAL = /[^A-Za-z\d]/

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen photo (its type or its size), or `undefined` when the file is acceptable. */
export const validateUserPhoto = (file: File): string | undefined => {
  if (!USER_FILE_LIMITS.extensions.some((extension) => extension === extensionOf(file.name))) return USER_MESSAGES.photoType
  if (file.size > megabytesToBytes(USER_FILE_LIMITS.maxSizeMb)) return USER_MESSAGES.photoTooLarge
  return undefined
}

const isValidPhone = (value: string) => PHONE.test(value)

const requiredText = (required: string, tooLong: string, max: number) => z.string().trim().min(1, required).max(max, tooLong)
const optionalText = (tooLong: string, max: number) => z.string().trim().max(max, tooLong)
const requiredPhone = (required: string, invalid: string) => z.string().trim().min(1, required).refine(isValidPhone, invalid)

/**
 * The schema of the form: a preview of the API validators that shows the same texts, so a refused form reads the same before and after
 * the call. The server stays authoritative: it also checks the e-mail is free, the role is an Acutis role and the state fits the
 * country, and it checks the photo by its content. `isNew` adds the password rules (the password is set on an add only);
 * `statesRequired` says whether a country has states (`GetCountries` -> `hasStates`), which makes the State required.
 */
export const userSchema = (isNew: boolean, statesRequired: (countryId: string) => boolean) =>
  z
    .object({
      firstName: requiredText(USER_MESSAGES.firstNameRequired, USER_MESSAGES.firstNameTooLong, USER_FIELD_LIMITS.firstName),
      middleName: optionalText(USER_MESSAGES.middleNameTooLong, USER_FIELD_LIMITS.middleName),
      lastName: requiredText(USER_MESSAGES.lastNameRequired, USER_MESSAGES.lastNameTooLong, USER_FIELD_LIMITS.lastName),
      gender: z.string().refine((value) => USER_GENDER_VALUES.includes(value), USER_MESSAGES.genderRequired),
      homePhone: z.string().trim().refine((value) => value === '' || isValidPhone(value), USER_MESSAGES.homePhoneInvalid),
      cellPhone: requiredPhone(USER_MESSAGES.cellPhoneRequired, USER_MESSAGES.cellPhoneInvalid),
      officePhone: requiredPhone(USER_MESSAGES.officePhoneRequired, USER_MESSAGES.officePhoneInvalid),
      address1: requiredText(USER_MESSAGES.address1Required, USER_MESSAGES.address1TooLong, USER_FIELD_LIMITS.address),
      address2: optionalText(USER_MESSAGES.address2TooLong, USER_FIELD_LIMITS.address),
      city: requiredText(USER_MESSAGES.cityRequired, USER_MESSAGES.cityTooLong, USER_FIELD_LIMITS.city),
      countryId: z.string().min(1, USER_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: requiredText(USER_MESSAGES.zipRequired, USER_MESSAGES.zipTooLong, USER_FIELD_LIMITS.zip).refine((value) => value === '' || US_ZIP.test(value), USER_MESSAGES.zipInvalid),
      email: z.string().trim().min(1, USER_MESSAGES.emailRequired).max(USER_FIELD_LIMITS.email, USER_MESSAGES.emailTooLong).pipe(z.email(USER_MESSAGES.emailInvalid)),
      roleId: z.string().min(1, USER_MESSAGES.roleRequired),
      isActive: z.string(),
      password: z.string(),
      confirmPassword: z.string(),
      photo: z.array(z.instanceof(File)).max(1),
      removePhoto: z.boolean(),
    })
    .superRefine((values, ctx) => {
      if (values.countryId !== '' && statesRequired(values.countryId) && values.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: USER_MESSAGES.stateRequired })
      const photoProblem = values.photo.map(validateUserPhoto).find((problem) => problem !== undefined)
      if (photoProblem) ctx.addIssue({ code: 'custom', path: ['photo'], message: photoProblem })
      if (!isNew) return
      const { password, confirmPassword } = values
      if (password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: USER_MESSAGES.passwordRequired })
      else if (password.length < USER_FIELD_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: ['password'], message: USER_MESSAGES.passwordTooShort })
      else if (password.length > USER_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['password'], message: USER_MESSAGES.passwordTooLong })
      else if (!(PASSWORD_UPPER.test(password) && PASSWORD_LOWER.test(password) && PASSWORD_DIGIT.test(password) && PASSWORD_SPECIAL.test(password))) ctx.addIssue({ code: 'custom', path: ['password'], message: USER_MESSAGES.passwordWeak })
      if (confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: USER_MESSAGES.confirmPasswordRequired })
      else if (confirmPassword !== password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: USER_MESSAGES.confirmPasswordMismatch })
    })

/** The schema of the Change Password dialog: the same password rules as an add (a preview of `UserPasswordDTOValidator`; the server is authoritative). */
export const userPasswordSchema = z
  .object({ newPassword: z.string(), confirmPassword: z.string() })
  .superRefine((values, ctx) => {
    const { newPassword, confirmPassword } = values
    if (newPassword === '') ctx.addIssue({ code: 'custom', path: ['newPassword'], message: USER_MESSAGES.newPasswordRequired })
    else if (newPassword.length < USER_FIELD_LIMITS.passwordMin) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: USER_MESSAGES.passwordTooShort })
    else if (newPassword.length > USER_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: USER_MESSAGES.passwordTooLong })
    else if (!(PASSWORD_UPPER.test(newPassword) && PASSWORD_LOWER.test(newPassword) && PASSWORD_DIGIT.test(newPassword) && PASSWORD_SPECIAL.test(newPassword))) ctx.addIssue({ code: 'custom', path: ['newPassword'], message: USER_MESSAGES.passwordWeak })
    if (confirmPassword === '') ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: USER_MESSAGES.confirmPasswordRequired })
    else if (confirmPassword !== newPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: USER_MESSAGES.confirmPasswordMismatch })
  })
