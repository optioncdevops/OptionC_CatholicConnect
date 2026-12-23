import { z } from 'zod'
import { isFutureIsoDate, wholeYearsSince } from '@app/utilities/dateFormat'
import type { MemberQuickAddList } from '../types/Member.types'

/** The column sizes of Parish.Member and Parish.MemberSacrament and the rules of the API validators (`MemberLimits`, `MemberDTOValidator`, `MemberUpdateDTOValidator`); the API is authoritative. */
export const MEMBER_FIELD_LIMITS = Object.freeze({
  code: 20, name: 100, email: 255, phone: 20, phoneMinDigits: 10, passwordMin: 8, passwordMax: 40, signInMinimumAge: 18, annualIncomeMax: 999_999_999_999.99,
  sacramentName: 50, sacramentPlace: 150, anointingPlace: 100, witness: 30,
  /** The name of a study level, program or occupation added with a + (`SupportDataLimits`: any list but User Role). */
  supportDataName: 100,
} as const)

/** The photo rules of the API validator (PNG or JPEG, at most 1 MB); the API checks the file signature again. */
export const MEMBER_FILE_LIMITS = Object.freeze({ maxSizeMb: 1, extensions: ['png', 'jpg', 'jpeg'] } as const)

/** The column sizes of Parish.MemberNote and the rules of the API validator (`MemberNoteLimits`, `MemberNoteDTOValidator`); the API is authoritative. */
export const MEMBER_NOTE_FIELD_LIMITS = Object.freeze({ title: 100, notes: 4000 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MEMBER_MESSAGES = Object.freeze({
  codeRequired: 'Member Code Is Required.',
  codeTooLong: 'Member Code Must Be 20 Characters Or Fewer.',
  familyRequired: 'The Selected Family Is Not Valid.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  personNameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  genderRequired: 'Gender Is Required.',
  ethnicityRequired: 'Ethnicity Is Required.',
  relationshipRequired: 'Relationship Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  annualIncomeInvalid: 'Enter A Valid Annual Income.',
  signInDataRequired: 'Sign-In Email And Password Are Required For Sign-In Access.',
  signInUnderAge: 'Sign-in access is not allowed for a member under 18.',
  loginEmailInvalid: 'Enter A Valid Sign-In Email Address.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  confirmPasswordMismatch: 'Password And Confirm Password Do Not Match.',
  photoTooLarge: 'Photo Must Be 1 MB Or Smaller.',
  photoInvalidType: 'Photo Must Be A PNG Or JPEG Image.',
  sacramentDateInFuture: 'A Sacrament Date Cannot Be In The Future.',
  sacramentNameTooLong: 'A Name In The Sacrament Details Must Be 50 Characters Or Fewer.',
  sacramentPlaceTooLong: 'A Parish Or Place In The Sacrament Details Must Be 150 Characters Or Fewer.',
  anointingPlaceTooLong: 'An Anointing Place Or Parish Must Be 100 Characters Or Fewer.',
  witnessTooLong: 'A Witness Name Must Be 30 Characters Or Fewer.',
  noteDateRequired: 'Date Is Required.',
  noteRequired: 'Note Is Required.',
  noteTitleTooLong: 'Title Must Be 100 Characters Or Fewer.',
  noteTooLong: 'Note Must Be 4000 Characters Or Fewer.',
  studyLevelNameRequired: 'Study Level Is Required.',
  programNameRequired: 'Program Is Required.',
  occupationNameRequired: 'Occupation Is Required.',
  supportDataNameTooLong: 'Name Is Too Long.',
  programStudyLevelRequired: 'Study Level Is Required.',
} as const)

/** The required message of the name of each list a + adds to. */
const QUICK_ADD_REQUIRED: Readonly<Record<MemberQuickAddList, string>> = Object.freeze({
  studyLevelId: MEMBER_MESSAGES.studyLevelNameRequired,
  programId: MEMBER_MESSAGES.programNameRequired,
  occupationId: MEMBER_MESSAGES.occupationNameRequired,
})

/** Rules of the quick add dialog of one list (a preview of `SupportDataDTOValidator`; the API also refuses a duplicate name). */
export const memberQuickAddSchema = (list: MemberQuickAddList) => z.object({
  name: z.string().trim().min(1, QUICK_ADD_REQUIRED[list]).max(MEMBER_FIELD_LIMITS.supportDataName, MEMBER_MESSAGES.supportDataNameTooLong),
})

/** Rules of Add Program (the + of Program): the name and the study level it belongs to (a preview of `SupportDataDTOValidator`, which refuses a program without one). */
export const memberProgramQuickAddSchema = z.object({
  name: z.string().trim().min(1, MEMBER_MESSAGES.programNameRequired).max(MEMBER_FIELD_LIMITS.supportDataName, MEMBER_MESSAGES.supportDataNameTooLong),
  studyLevelId: z.string().min(1, MEMBER_MESSAGES.programStudyLevelRequired),
})

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/** A password holds an upper-case letter, a lower-case letter, a digit and a character that is none of those (the portal's policy, `MemberLimits.PasswordPattern`). */
export const MEMBER_PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

const validPhone = (value: string): boolean => PHONE_PATTERN.test(value)
const validPassword = (value: string): boolean => value.length >= MEMBER_FIELD_LIMITS.passwordMin && value.length <= MEMBER_FIELD_LIMITS.passwordMax && MEMBER_PASSWORD_PATTERN.test(value)

/** The photo of the upload control: PNG or JPEG by extension and at most 1 MB (the API checks the file signature again); `undefined` when the file is fine. */
export const validateMemberPhoto = (file: File): string | undefined => {
  const extension = file.name.split('.').pop()?.toLowerCase() ?? ''
  if (!(MEMBER_FILE_LIMITS.extensions as readonly string[]).includes(extension)) return MEMBER_MESSAGES.photoInvalidType
  if (file.size > MEMBER_FILE_LIMITS.maxSizeMb * 1024 * 1024) return MEMBER_MESSAGES.photoTooLarge
  return undefined
}

const optionalEmail = (value: string): boolean => value === '' || (value.length <= MEMBER_FIELD_LIMITS.email && z.email().safeParse(value).success)
const sacramentName = () => z.string().trim().max(MEMBER_FIELD_LIMITS.sacramentName, MEMBER_MESSAGES.sacramentNameTooLong)
const sacramentPlace = () => z.string().trim().max(MEMBER_FIELD_LIMITS.sacramentPlace, MEMBER_MESSAGES.sacramentPlaceTooLong)
const anointingPlace = () => z.string().trim().max(MEMBER_FIELD_LIMITS.anointingPlace, MEMBER_MESSAGES.anointingPlaceTooLong)
const witness = () => z.string().trim().max(MEMBER_FIELD_LIMITS.witness, MEMBER_MESSAGES.witnessTooLong)

/**
 * The schema of the member form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish does not
 * generate codes (the field is then shown); `passwordRequired` is true when sign-in access needs a typed password (an add, or a member without
 * an account) - on an edit of a member with an account an empty password keeps the current one. The server checks everything again, and also
 * that the code, the sign-in e-mail and the lookups are valid and free.
 */
export const memberSchema = (codeRequired: boolean, passwordRequired: boolean) =>
  z
    .object({
      code: z.string().trim().max(MEMBER_FIELD_LIMITS.code, MEMBER_MESSAGES.codeTooLong),
      familyId: z.string().min(1, MEMBER_MESSAGES.familyRequired),
      prefixId: z.string(),
      firstName: z.string().trim().min(1, MEMBER_MESSAGES.firstNameRequired).max(MEMBER_FIELD_LIMITS.name, MEMBER_MESSAGES.personNameTooLong),
      middleName: z.string().trim().max(MEMBER_FIELD_LIMITS.name, MEMBER_MESSAGES.personNameTooLong),
      lastName: z.string().trim().min(1, MEMBER_MESSAGES.lastNameRequired).max(MEMBER_FIELD_LIMITS.name, MEMBER_MESSAGES.personNameTooLong),
      dateOfBirth: z.string().min(1, MEMBER_MESSAGES.dateOfBirthRequired),
      gender: z.string().min(1, MEMBER_MESSAGES.genderRequired),
      isHispanic: z.string(),
      ethnicityId: z.string().min(1, MEMBER_MESSAGES.ethnicityRequired),
      relationshipTypeId: z.string().min(1, MEMBER_MESSAGES.relationshipRequired),
      email: z.string().trim().refine(optionalEmail, MEMBER_MESSAGES.emailInvalid),
      mobile: z.string().trim().min(1, MEMBER_MESSAGES.mobileRequired).refine(validPhone, MEMBER_MESSAGES.mobileInvalid),
      bloodGroupId: z.string(),
      maritalStatus: z.string(),
      studyLevelId: z.string(),
      programId: z.string(),
      occupationId: z.string(),
      annualIncome: z.number().min(0, MEMBER_MESSAGES.annualIncomeInvalid).max(MEMBER_FIELD_LIMITS.annualIncomeMax, MEMBER_MESSAGES.annualIncomeInvalid).optional(),
      isActive: z.boolean(),
      hasPortalAccess: z.boolean(),
      loginEmail: z.string().trim(),
      password: z.string(),
      confirmPassword: z.string(),
      photo: z.array(z.instanceof(File)),
      removePhoto: z.boolean(),
      baptismDate: z.string(),
      baptismGodfather: sacramentName(),
      baptismGodmother: sacramentName(),
      baptismParish: sacramentPlace(),
      baptismPastor: sacramentName(),
      baptismPlace: sacramentPlace(),
      eucharistDate: z.string(),
      eucharistParish: sacramentPlace(),
      eucharistPastor: sacramentName(),
      eucharistPlace: sacramentPlace(),
      confirmationDate: z.string(),
      confirmationParish: sacramentPlace(),
      confirmationPastor: sacramentName(),
      confirmationPlace: sacramentPlace(),
      confirmationSponsor: sacramentPlace(),
      matrimonyDate: z.string(),
      matrimonyHusband: sacramentPlace(),
      matrimonyWife: sacramentPlace(),
      matrimonyParish: sacramentPlace(),
      matrimonyPastor: sacramentName(),
      matrimonyPlace: sacramentPlace(),
      matrimonyWitness1: witness(),
      matrimonyWitness2: witness(),
      anointingDate: z.string(),
      anointingPlace: anointingPlace(),
      anointingParish: anointingPlace(),
      anointingPastor: sacramentName(),
      burialPlace: sacramentPlace(),
      burialRites: sacramentPlace(),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: MEMBER_MESSAGES.codeRequired })
      if (isFutureIsoDate(v.dateOfBirth)) ctx.addIssue({ code: 'custom', path: ['dateOfBirth'], message: MEMBER_MESSAGES.dateOfBirthInFuture })
      const photoError = v.photo[0] ? validateMemberPhoto(v.photo[0]) : undefined
      if (photoError) ctx.addIssue({ code: 'custom', path: ['photo'], message: photoError })
      for (const field of ['baptismDate', 'eucharistDate', 'confirmationDate', 'matrimonyDate', 'anointingDate'] as const) {
        if (isFutureIsoDate(v[field])) ctx.addIssue({ code: 'custom', path: [field], message: MEMBER_MESSAGES.sacramentDateInFuture })
      }
      if (v.password !== '') {
        if (!validPassword(v.password)) ctx.addIssue({ code: 'custom', path: ['password'], message: MEMBER_MESSAGES.passwordInvalid })
        if (v.confirmPassword !== v.password) ctx.addIssue({ code: 'custom', path: ['confirmPassword'], message: MEMBER_MESSAGES.confirmPasswordMismatch })
      }
      if (!v.hasPortalAccess) return
      if ((wholeYearsSince(v.dateOfBirth) ?? MEMBER_FIELD_LIMITS.signInMinimumAge) < MEMBER_FIELD_LIMITS.signInMinimumAge) ctx.addIssue({ code: 'custom', path: ['hasPortalAccess'], message: MEMBER_MESSAGES.signInUnderAge })
      if (v.loginEmail === '') ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: MEMBER_MESSAGES.signInDataRequired })
      else if (!optionalEmail(v.loginEmail)) ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: MEMBER_MESSAGES.loginEmailInvalid })
      if (passwordRequired && v.password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: MEMBER_MESSAGES.signInDataRequired })
    })

/** The schema of the note dialog: the date, the title length and the text. The server checks the member and the duplicate rule again. */
export const memberNoteSchema = () =>
  z.object({
    noteDate: z.string().min(1, MEMBER_MESSAGES.noteDateRequired),
    title: z.string().trim().max(MEMBER_NOTE_FIELD_LIMITS.title, MEMBER_MESSAGES.noteTitleTooLong),
    notes: z.string().trim().min(1, MEMBER_MESSAGES.noteRequired).max(MEMBER_NOTE_FIELD_LIMITS.notes, MEMBER_MESSAGES.noteTooLong),
  })
