import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { digitsOnly } from '@app/utilities/inputFormat'

/** The column sizes of dbo.InstitutionStaff (`StaffLimits` of the Institution API); the API validator is authoritative. */
export const STAFF_FIELD_LIMITS = Object.freeze({ name: 100, email: 255, phone: 20, addressLine: 255, city: 100, zipCode: 10, notes: 1000, personSearchMin: 3 } as const)

/** The file rules of Import Staff (`StaffImportLimits` of the API): one .xlsx of at most 2 MB and 1,000 rows. */
export const STAFF_IMPORT_LIMITS = Object.freeze({ maxSizeMb: 2, maxRows: 1000, extensions: ['xlsx'] } as const)

/** The texts of the form rules (the same as `StaffMessages` / `InstitutionMessages` of the API). */
export const STAFF_MESSAGES = Object.freeze({
  personSourceRequired: 'Choose Who The Person Is.',
  personRequired: 'Select A Person.',
  firstNameRequired: 'First Name Is Required.',
  firstNameTooLong: 'First Name Must Be At Most 100 Characters.',
  lastNameRequired: 'Last Name Is Required.',
  lastNameTooLong: 'Last Name Must Be At Most 100 Characters.',
  emailInvalid: 'Enter A Valid Email Address.',
  emailTooLong: 'Email Must Be At Most 255 Characters.',
  phoneTooLong: 'Phone Must Be At Most 20 Characters.',
  phoneInvalid: 'Enter A Valid Phone Number Of At Least 10 Digits.',
  addressLineTooLong: 'Address Line Must Be At Most 255 Characters.',
  cityTooLong: 'City Must Be At Most 100 Characters.',
  zipCodeTooLong: 'Zip Code Must Be At Most 10 Characters.',
  zipCodeInvalid: 'Enter A Valid Zip Code (12345 Or 12345-6789).',
  notesTooLong: 'Notes Must Be At Most 1000 Characters.',
  jobRoleRequired: 'Job Role Is Required.',
  dateFromRequired: 'Date From Is Required.',
  dateToRequired: 'Date To Is Required.',
  dateToFuture: 'Date To Must Not Be In The Future.',
  dateToBeforeDateFrom: 'Date To Must Not Be Before Date From.',
  fileRequired: 'File Is Required.',
  fileTooLarge: 'File Must Be At Most 2 MB.',
  fileType: 'File Must Be An Excel Workbook (.xlsx).',
} as const)

/** A phone: digits, spaces and + ( ) - . only, with at least 10 digits (`InstitutionProfileLimits.PhonePattern` / `PhoneMinDigits` of the API, the institution profile's rule). */
const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const PHONE_MIN_DIGITS = 10

/** A US zip code: 12345 or 12345-6789 (`InstitutionProfileLimits.UnitedStatesZipPattern`; the staff address is a US address). */
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** The kind of person of an entered person (`StaffSource.Entered`). */
export const ENTERED_PERSON_SOURCE = '1'

const optionalText = (max: number, message: string) => z.string().trim().max(max, message)

/** The schema of the staff form; `isNew` adds the person rules of Add Staff. A preview of the API validator with the same texts. */
export const staffSchema = (isNew: boolean) =>
  z
    .object({
      personSource: z.string(),
      personId: z.string(),
      firstName: optionalText(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.firstNameTooLong),
      lastName: optionalText(STAFF_FIELD_LIMITS.name, STAFF_MESSAGES.lastNameTooLong),
      email: optionalText(STAFF_FIELD_LIMITS.email, STAFF_MESSAGES.emailTooLong),
      phone: optionalText(STAFF_FIELD_LIMITS.phone, STAFF_MESSAGES.phoneTooLong),
      addressLine1: optionalText(STAFF_FIELD_LIMITS.addressLine, STAFF_MESSAGES.addressLineTooLong),
      addressLine2: optionalText(STAFF_FIELD_LIMITS.addressLine, STAFF_MESSAGES.addressLineTooLong),
      city: optionalText(STAFF_FIELD_LIMITS.city, STAFF_MESSAGES.cityTooLong),
      zipCode: optionalText(STAFF_FIELD_LIMITS.zipCode, STAFF_MESSAGES.zipCodeTooLong),
      jobRoleId: z.string().min(1, STAFF_MESSAGES.jobRoleRequired),
      dateFrom: z.string().min(1, STAFF_MESSAGES.dateFromRequired),
      notes: optionalText(STAFF_FIELD_LIMITS.notes, STAFF_MESSAGES.notesTooLong),
    })
    .superRefine((v, ctx) => {
      const entered = v.personSource === ENTERED_PERSON_SOURCE
      if (isNew && v.personSource === '') ctx.addIssue({ code: 'custom', path: ['personSource'], message: STAFF_MESSAGES.personSourceRequired })
      if (isNew && !entered && v.personSource !== '' && v.personId === '') ctx.addIssue({ code: 'custom', path: ['personId'], message: STAFF_MESSAGES.personRequired })
      if ((entered || !isNew) && v.firstName === '') ctx.addIssue({ code: 'custom', path: ['firstName'], message: STAFF_MESSAGES.firstNameRequired })
      if ((entered || !isNew) && v.lastName === '') ctx.addIssue({ code: 'custom', path: ['lastName'], message: STAFF_MESSAGES.lastNameRequired })
      if (entered && v.email !== '' && !z.email().safeParse(v.email).success) ctx.addIssue({ code: 'custom', path: ['email'], message: STAFF_MESSAGES.emailInvalid })
      if (entered && v.phone !== '' && v.phone.length <= STAFF_FIELD_LIMITS.phone && (!PHONE_PATTERN.test(v.phone) || digitsOnly(v.phone).length < PHONE_MIN_DIGITS)) ctx.addIssue({ code: 'custom', path: ['phone'], message: STAFF_MESSAGES.phoneInvalid })
      if (entered && v.zipCode !== '' && v.zipCode.length <= STAFF_FIELD_LIMITS.zipCode && !ZIP_PATTERN.test(v.zipCode)) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: STAFF_MESSAGES.zipCodeInvalid })
    })

/** The schema of the End dialog: a last day not in the future and not before the row's Date From. */
export const staffEndSchema = (dateFrom: string, today: string) =>
  z.object({ dateTo: z.string().min(1, STAFF_MESSAGES.dateToRequired) }).superRefine((v, ctx) => {
    if (v.dateTo !== '' && v.dateTo > today) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: STAFF_MESSAGES.dateToFuture })
    else if (v.dateTo !== '' && v.dateTo < dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: STAFF_MESSAGES.dateToBeforeDateFrom })
  })

/** The problem with an import workbook (none, wrong type, larger than 2 MB), or `undefined` when it is acceptable. */
export const validateStaffImportFile = (file: File | undefined): string | undefined => {
  if (!file) return STAFF_MESSAGES.fileRequired
  const allowed: readonly string[] = STAFF_IMPORT_LIMITS.extensions
  if (!allowed.includes(file.name.split('.').pop()?.toLowerCase() ?? '')) return STAFF_MESSAGES.fileType
  if (file.size > megabytesToBytes(STAFF_IMPORT_LIMITS.maxSizeMb)) return STAFF_MESSAGES.fileTooLarge
  return undefined
}
