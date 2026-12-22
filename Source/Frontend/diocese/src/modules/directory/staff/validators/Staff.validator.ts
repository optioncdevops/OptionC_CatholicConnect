import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { containsHtmlTag, isCityName, isCodeText, isNameText, isPossibleZipCode, isUsPhoneNumber } from '@app/utilities/textRules'

/*
 * Form rules of the Staff screens: a preview of the API validators (`StaffBaseDTOValidator`, `StaffDTOValidator`, `StaffUpdateDTOValidator` and `StaffPhotoDTOValidator`, all authoritative)
 * with the same limits (the dbo.UserDetails, Diocese.Person and Diocese.Staff column sizes) and the legacy formats (mobile mask, zip code, the password strength rule). The legacy form
 * required the blood group, the gender and the mobile number, so they are required here.
 */

/** Column sizes of dbo.UserDetails, Diocese.Person and Diocese.Staff, and the password length of the API validator. */
export const STAFF_FIELD_LIMITS = Object.freeze({
  code: 15,
  name: 100,
  middleName: 50,
  email: 255,
  mobile: 14,
  address: 255,
  city: 100,
  zip: 10,
  passwordMin: 8,
  passwordMax: 40,
  maxRoles: 20,
} as const)

/** The image rules of the API (`StaffLimits.ImageMaxBytes`, `DioceseImageDTOValidator`): a PNG or JPEG of at most 1 MB. */
export const STAFF_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const STAFF_MESSAGES = Object.freeze({
  codeRequired: 'Staff Id Is Required.',
  codeTooLong: 'Staff Id Is Too Long.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Is Too Long.',
  middleNameTooLong: 'Middle Name Is Too Long.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Is Too Long.',
  genderRequired: 'Gender Is Required.',
  birthDateFuture: 'Date Of Birth Cannot Be In The Future.',
  bloodGroupRequired: 'Blood Group Is Required.',
  rolesRequired: 'At Least One Role Is Required.',
  primaryRoleRequired: 'Primary Role Is Required.',
  primaryRoleNotSelected: 'The Primary Role Must Be One Of The Selected Roles.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Valid Mobile Number, For Example (202) 555-0123.',
  codeInvalid: 'Staff Id Must Start With A Letter Or Digit And Contain Only Letters, Digits, Periods, Underscores And Hyphens.',
  nameInvalid: 'A Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  addressLineHtml: 'An Address Line Must Not Contain HTML Tags.',
  cityInvalid: 'City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  mailingCityInvalid: 'Mailing City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  emailInvalid: 'Enter A Valid Email Address.',
  addressLine1Required: 'Address Line 1 Is Required.',
  addressLineTooLong: 'An Address Line Is Too Long.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Is Too Long.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipRequired: 'Zip Code Is Required.',
  zipInvalid: 'Enter A Valid Zip Code.',
  zipImpossible: 'Enter A Valid Zip Code, For Example 45202.',
  mailingAddressLine1Required: 'Mailing Address Line 1 Is Required.',
  mailingCityRequired: 'Mailing City Is Required.',
  mailingCountryRequired: 'Mailing Country Is Required.',
  mailingStateRequired: 'Mailing State Is Required.',
  mailingZipRequired: 'Mailing Zip Code Is Required.',
  mailingZipInvalid: 'Enter A Valid Mailing Zip Code.',
  loginEmailRequired: 'User Name Is Required.',
  loginEmailInvalid: 'Enter A Valid User Name As An Email Address.',
  passwordRequired: 'Password Is Required.',
  passwordLength: 'Password Must Be 8 To 40 Characters.',
  passwordWeak: 'Password Must Contain An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordMismatch: 'Password And Confirm Password Do Not Match.',
  imageRequired: 'An Image Is Required.',
  imageEmpty: 'The Image Is Empty.',
  imageType: 'An Image Must Be A PNG Or JPEG Image.',
  imageSize: 'An Image Must Be 1 MB Or Smaller.',
} as const)

const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const PASSWORD_STRENGTH_PATTERN = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** A plain text of at most `max` characters that carries no HTML tag (empty is allowed; a required field adds its own `min`). */
const optionalText = (max: number, message: string, htmlMessage: string) => z.string().trim().max(max, message).refine((value) => !containsHtmlTag(value), htmlMessage)

/**
 * The schema of the staff form (every field is text, a boolean or the list of role ids; `toInput` of the module turns it into the API body). On an add the code is required when the
 * diocese types its codes (`codeRequired`) and the password is required; on an edit the code is shown but not changed and the password is typed only to change it.
 */
export const staffSchema = (isNew: boolean, codeRequired: boolean) =>
  z
    .object({
      code: z.string().trim().max(STAFF_FIELD_LIMITS.code, STAFF_MESSAGES.codeTooLong).refine(isCodeText, STAFF_MESSAGES.codeInvalid),
      prefixId: z.string(),
      firstName: z.string().trim().min(1, STAFF_MESSAGES.firstNameRequired).max(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.firstNameTooLong).refine(isNameText, STAFF_MESSAGES.nameInvalid),
      middleName: z.string().trim().max(STAFF_FIELD_LIMITS.middleName, STAFF_MESSAGES.middleNameTooLong).refine(isNameText, STAFF_MESSAGES.nameInvalid),
      lastName: z.string().trim().min(1, STAFF_MESSAGES.lastNameRequired).max(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.lastNameTooLong).refine(isNameText, STAFF_MESSAGES.nameInvalid),
      gender: z.string().min(1, STAFF_MESSAGES.genderRequired),
      birthDate: z.string().refine((value) => value === '' || !isFutureIsoDate(value), STAFF_MESSAGES.birthDateFuture),
      bloodGroupId: z.string().min(1, STAFF_MESSAGES.bloodGroupRequired),
      parishId: z.string(),
      missionParishId: z.string(),
      roleIds: z.array(z.string()).min(1, STAFF_MESSAGES.rolesRequired).max(STAFF_FIELD_LIMITS.maxRoles, STAFF_MESSAGES.rolesRequired),
      primaryRoleId: z.string().min(1, STAFF_MESSAGES.primaryRoleRequired),
      mobile: z.string().trim().min(1, STAFF_MESSAGES.mobileRequired).refine(isUsPhoneNumber, STAFF_MESSAGES.mobileInvalid),
      contactEmail: z.string().trim().max(STAFF_FIELD_LIMITS.email, STAFF_MESSAGES.emailInvalid),
      addressLine1: z.string().trim().min(1, STAFF_MESSAGES.addressLine1Required).max(STAFF_FIELD_LIMITS.address, STAFF_MESSAGES.addressLineTooLong).refine((value) => !containsHtmlTag(value), STAFF_MESSAGES.addressLineHtml),
      addressLine2: optionalText(STAFF_FIELD_LIMITS.address, STAFF_MESSAGES.addressLineTooLong, STAFF_MESSAGES.addressLineHtml),
      city: z.string().trim().min(1, STAFF_MESSAGES.cityRequired).max(STAFF_FIELD_LIMITS.city, STAFF_MESSAGES.cityTooLong).refine(isCityName, STAFF_MESSAGES.cityInvalid),
      countryId: z.string().min(1, STAFF_MESSAGES.countryRequired),
      stateId: z.string().min(1, STAFF_MESSAGES.stateRequired),
      zipCode: z.string().trim().min(1, STAFF_MESSAGES.zipRequired).regex(ZIP_PATTERN, STAFF_MESSAGES.zipInvalid).refine(isPossibleZipCode, STAFF_MESSAGES.zipImpossible),
      mailingSameAsAddress: z.boolean(),
      mailingAddressLine1: optionalText(STAFF_FIELD_LIMITS.address, STAFF_MESSAGES.addressLineTooLong, STAFF_MESSAGES.addressLineHtml),
      mailingAddressLine2: optionalText(STAFF_FIELD_LIMITS.address, STAFF_MESSAGES.addressLineTooLong, STAFF_MESSAGES.addressLineHtml),
      mailingCity: z.string().trim().max(STAFF_FIELD_LIMITS.city, STAFF_MESSAGES.cityTooLong).refine(isCityName, STAFF_MESSAGES.mailingCityInvalid),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim(),
      loginEmail: z.string().trim().min(1, STAFF_MESSAGES.loginEmailRequired).max(STAFF_FIELD_LIMITS.email, STAFF_MESSAGES.loginEmailInvalid).pipe(z.email(STAFF_MESSAGES.loginEmailInvalid)),
      password: z.string(),
      confirmPassword: z.string(),
      isLocked: z.boolean(),
      isActive: z.boolean(),
      notes: z.string(),
    })
    .superRefine((v, ctx) => {
      if (isNew && codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: STAFF_MESSAGES.codeRequired })
      if (v.contactEmail !== '' && !z.email().safeParse(v.contactEmail).success) ctx.addIssue({ code: 'custom', path: ['contactEmail'], message: STAFF_MESSAGES.emailInvalid })
      if (v.primaryRoleId !== '' && v.roleIds.length > 0 && !v.roleIds.includes(v.primaryRoleId)) ctx.addIssue({ code: 'custom', path: ['primaryRoleId'], message: STAFF_MESSAGES.primaryRoleNotSelected })
      if (!v.mailingSameAsAddress) {
        if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: STAFF_MESSAGES.mailingAddressLine1Required })
        if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: STAFF_MESSAGES.mailingCityRequired })
        if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: STAFF_MESSAGES.mailingCountryRequired })
        if (v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: STAFF_MESSAGES.mailingStateRequired })
        if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: STAFF_MESSAGES.mailingZipRequired })
        else if (!ZIP_PATTERN.test(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: STAFF_MESSAGES.mailingZipInvalid })
        else if (!isPossibleZipCode(v.mailingZipCode)) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: STAFF_MESSAGES.zipImpossible })
      }
      if (isNew && v.password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: STAFF_MESSAGES.passwordRequired })
      if (v.password !== '' && (v.password.length < STAFF_FIELD_LIMITS.passwordMin || v.password.length > STAFF_FIELD_LIMITS.passwordMax)) ctx.addIssue({ code: 'custom', path: ['password'], message: STAFF_MESSAGES.passwordLength })
      else if (v.password !== '' && !PASSWORD_STRENGTH_PATTERN.test(v.password)) ctx.addIssue({ code: 'custom', path: ['password'], message: STAFF_MESSAGES.passwordWeak })
      if (v.password !== v.confirmPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: STAFF_MESSAGES.passwordMismatch })
    })

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with a chosen photo (none chosen, empty, not a PNG or JPEG, larger than 1 MB), or `undefined` when it is acceptable. The API checks the content too. */
export const validateStaffImage = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = STAFF_FILE_LIMITS.extensions
  if (!file) return STAFF_MESSAGES.imageRequired
  if (!allowed.includes(extensionOf(file.name))) return STAFF_MESSAGES.imageType
  if (file.size === 0) return STAFF_MESSAGES.imageEmpty
  if (file.size > megabytesToBytes(STAFF_FILE_LIMITS.maxSizeMb)) return STAFF_MESSAGES.imageSize
  return undefined
}

/** The import file rules of the API (`StaffImportLimits`): one Excel workbook (.xlsx) of at most 2 MB and 1,000 rows. */
export const STAFF_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 1000, extensions: ['xlsx'] } as const)

/** The texts of the import file check: Title Case sentences that name the field. */
export const STAFF_IMPORT_MESSAGES = Object.freeze({
  fileRequired: 'File Is Required.',
  fileEmpty: 'File Is Empty.',
  fileType: 'File Must Be An Excel Workbook (.xlsx).',
  fileSize: 'File Must Be At Most 2 MB.',
} as const)

/** The problem with the chosen import file (none chosen, empty, wrong type, larger than the limit), or `undefined` when it is acceptable. The upload step uses it before the post. */
export const validateStaffImportFile = (file: File | undefined): string | undefined => {
  const allowed: readonly string[] = STAFF_IMPORT_LIMITS.extensions
  if (!file) return STAFF_IMPORT_MESSAGES.fileRequired
  if (!allowed.includes(extensionOf(file.name))) return STAFF_IMPORT_MESSAGES.fileType
  if (file.size === 0) return STAFF_IMPORT_MESSAGES.fileEmpty
  if (file.size > megabytesToBytes(STAFF_IMPORT_LIMITS.maxSizeMb)) return STAFF_IMPORT_MESSAGES.fileSize
  return undefined
}

/** The default password of the import (the rules of the staff form and of the API validator, which is authoritative): required, 8 to 40 characters, all four kinds of character, typed twice. */
export const staffImportPasswordSchema = z
  .object({ defaultPassword: z.string(), confirmPassword: z.string() })
  .superRefine((v, ctx) => {
    if (v.defaultPassword === '') ctx.addIssue({ code: 'custom', path: ['defaultPassword'], message: STAFF_MESSAGES.passwordRequired })
    else if (v.defaultPassword.length < STAFF_FIELD_LIMITS.passwordMin || v.defaultPassword.length > STAFF_FIELD_LIMITS.passwordMax) ctx.addIssue({ code: 'custom', path: ['defaultPassword'], message: STAFF_MESSAGES.passwordLength })
    else if (!PASSWORD_STRENGTH_PATTERN.test(v.defaultPassword)) ctx.addIssue({ code: 'custom', path: ['defaultPassword'], message: STAFF_MESSAGES.passwordWeak })
    if (v.defaultPassword !== v.confirmPassword) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: STAFF_MESSAGES.passwordMismatch })
  })
