import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'

/** Field sizes of an application (the platform's person and address columns); the API validator is authoritative. */
export const ADMISSIONS_FIELD_LIMITS = Object.freeze({
  name: 100, email: 255, address: 200, city: 100, state: 100, parish: 150, school: 150, program: 100, years: 20, priorFormation: 1000, reason: 500, note: 500, fileName: 150,
} as const)

/** Age at which a person no longer needs a parent or guardian on the file. */
const ADULT_AGE_MONTHS = 18 * 12

const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const YEARS_PATTERN = /^\d{4}(-\d{4})?$/

export const ADMISSIONS_MESSAGES = Object.freeze({
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthFuture: 'Date Of Birth Cannot Be In The Future.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  addressRequired: 'Address Is Required.',
  cityRequired: 'City Is Required.',
  stateRequired: 'State Is Required.',
  guardianNameRequired: 'Parent Or Guardian Name Is Required For An Applicant Under 18.',
  guardianEmailRequired: 'Parent Or Guardian Email Is Required For An Applicant Under 18.',
  guardianPhoneRequired: 'Parent Or Guardian Phone Is Required For An Applicant Under 18.',
  sponsorRequired: 'Sponsor Is Required.',
  sponsorContactRequired: 'Sponsor Contact Is Required.',
  pathRequired: 'Path Is Required.',
  startYearRequired: 'Start Year Is Required.',
  educationRequired: 'Add At Least One School.',
  schoolRequired: 'School Is Required.',
  programRequired: 'Program Is Required.',
  yearsRequired: 'Years Are Required.',
  yearsInvalid: 'Enter The Years As 2020 Or 2020-2024.',
  startingReasonRequired: 'A Reason Is Required To Start In Another Stage.',
  startDateRequired: 'Start Date Is Required.',
  stageRequired: 'Starting Stage Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  reasonRequired: 'Reason Is Required.',
  noteRequired: 'Note Is Required.',
  fileNameRequired: 'File Name Is Required.',
} as const)

/** True when a person born on `dateOfBirth` is under 18 on `today` (both `yyyy-MM-dd`). */
export const isUnder18 = (dateOfBirth: string, today: string): boolean => dateOfBirth !== '' && shiftIsoDate(dateOfBirth, ADULT_AGE_MONTHS) > today

const required = (limit: number, message: string) => z.string().trim().min(1, message).max(limit)
const optionalPhone = z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), ADMISSIONS_MESSAGES.phoneInvalid)

const educationSchema = z.object({
  school: required(ADMISSIONS_FIELD_LIMITS.school, ADMISSIONS_MESSAGES.schoolRequired),
  program: required(ADMISSIONS_FIELD_LIMITS.program, ADMISSIONS_MESSAGES.programRequired),
  years: z.string().trim().min(1, ADMISSIONS_MESSAGES.yearsRequired).refine((value) => value === '' || YEARS_PATTERN.test(value), ADMISSIONS_MESSAGES.yearsInvalid),
})

/** Add Application; `today` decides whether the applicant is under 18 (the parent or guardian is then required). */
export const applicationSchema = (today: string) => z.object({
  firstName: required(ADMISSIONS_FIELD_LIMITS.name, ADMISSIONS_MESSAGES.firstNameRequired),
  lastName: required(ADMISSIONS_FIELD_LIMITS.name, ADMISSIONS_MESSAGES.lastNameRequired),
  dateOfBirth: z.string().min(1, ADMISSIONS_MESSAGES.dateOfBirthRequired).refine((value) => value === '' || value <= today, ADMISSIONS_MESSAGES.dateOfBirthFuture),
  email: z.string().trim().min(1, ADMISSIONS_MESSAGES.emailRequired).max(ADMISSIONS_FIELD_LIMITS.email).pipe(z.email(ADMISSIONS_MESSAGES.emailInvalid)),
  phone: optionalPhone,
  address: required(ADMISSIONS_FIELD_LIMITS.address, ADMISSIONS_MESSAGES.addressRequired),
  city: required(ADMISSIONS_FIELD_LIMITS.city, ADMISSIONS_MESSAGES.cityRequired),
  state: required(ADMISSIONS_FIELD_LIMITS.state, ADMISSIONS_MESSAGES.stateRequired),
  parish: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.parish),
  guardianName: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.name),
  guardianEmail: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, ADMISSIONS_MESSAGES.emailInvalid),
  guardianPhone: optionalPhone,
  sponsorId: z.string().min(1, ADMISSIONS_MESSAGES.sponsorRequired),
  sponsorContact: required(ADMISSIONS_FIELD_LIMITS.name, ADMISSIONS_MESSAGES.sponsorContactRequired),
  path: z.string().min(1, ADMISSIONS_MESSAGES.pathRequired),
  startYear: z.string().min(1, ADMISSIONS_MESSAGES.startYearRequired),
  education: z.array(educationSchema).min(1, ADMISSIONS_MESSAGES.educationRequired),
  priorFormation: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.priorFormation),
  startingStageOther: z.boolean(),
  startingStageReason: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.reason),
}).superRefine((values, context) => {
  if (isUnder18(values.dateOfBirth, today)) {
    if (values.guardianName === '') context.addIssue({ code: 'custom', path: ['guardianName'], message: ADMISSIONS_MESSAGES.guardianNameRequired })
    if (values.guardianEmail === '') context.addIssue({ code: 'custom', path: ['guardianEmail'], message: ADMISSIONS_MESSAGES.guardianEmailRequired })
    if (values.guardianPhone === '') context.addIssue({ code: 'custom', path: ['guardianPhone'], message: ADMISSIONS_MESSAGES.guardianPhoneRequired })
  }
  if (values.startingStageOther && values.startingStageReason === '') context.addIssue({ code: 'custom', path: ['startingStageReason'], message: ADMISSIONS_MESSAGES.startingReasonRequired })
})

export const acceptSchema = z.object({
  startDate: z.string().min(1, ADMISSIONS_MESSAGES.startDateRequired),
  stage: z.string().min(1, ADMISSIONS_MESSAGES.stageRequired),
  yearLevel: z.string().min(1, ADMISSIONS_MESSAGES.yearLevelRequired),
  formatorId: z.string(),
})

export const returnSchema = z.object({ reason: required(ADMISSIONS_FIELD_LIMITS.reason, ADMISSIONS_MESSAGES.reasonRequired) })

export const noteSchema = z.object({ reason: required(ADMISSIONS_FIELD_LIMITS.note, ADMISSIONS_MESSAGES.noteRequired) })

export const fileSchema = z.object({ fileName: required(ADMISSIONS_FIELD_LIMITS.fileName, ADMISSIONS_MESSAGES.fileNameRequired) })
