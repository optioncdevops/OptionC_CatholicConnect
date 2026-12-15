import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'

/** Field sizes of an application (`AdmissionLimits`, `AuthenticationLimits.EmailMaxLength`); the API validator is authoritative. */
export const ADMISSIONS_FIELD_LIMITS = Object.freeze({
  name: 100, email: 255, address: 200, city: 100, zip: 20, parish: 200, contact: 150, school: 150, program: 150, years: 150, priorFormation: 1000, reason: 500, returnReason: 1000,
  note: 500, educationRows: 10, occupation: 100, ethnicity: 100,
} as const)

/** An uploaded paper (`FileSignature.DetectDocumentOrWebp`, `AdmissionLimits.FileMaxBytes`): PDF, PNG, JPEG or WebP up to 10 MB. */
export const ADMISSIONS_FILE_LIMITS = Object.freeze({ extensions: ['pdf', 'png', 'jpg', 'jpeg', 'webp'], maxSizeMb: 10 } as const)

/** Formation stages (`Seminary.Stage`, `SetupLimits.Stage*`): 1 to 4 the PPF stages, 5 the Minor Seminary pathway. */
export const STAGES = Object.freeze([
  { id: 1, name: 'Propaedeutic' }, { id: 2, name: 'Discipleship' }, { id: 3, name: 'Configuration' }, { id: 4, name: 'Vocational Synthesis' }, { id: 5, name: 'Minor Seminary Pathway' },
] as const)
export const STAGE_PROPAEDEUTIC = 1
export const STAGE_MINOR_PATHWAY = 5

/** Path of an application (`AdmissionLimits.Path*`): 1 Minor Seminary, 2 College, 3 Pre-Theology. */
export const PATHS = Object.freeze([{ id: 1, name: 'Minor Seminary' }, { id: 2, name: 'College' }, { id: 3, name: 'Pre-Theology' }] as const)
export const PATH_MINOR = 1

/** Application status: 1 New, 2 Missing Items, 3 Ready, 4 Accepted, 5 Returned. */
export const APPLICATION_STATUS = Object.freeze({ new: 1, missingItems: 2, ready: 3, accepted: 4, returned: 5 } as const)

/** Checklist row status (`AdmissionLimits.Item*`): 1 Missing, 2 Received, 3 Waived. */
export const ITEM_STATUS = Object.freeze({ missing: 1, received: 2, waived: 3 } as const)

/** Answer of "Are You A United States Citizen?": the value that asks for the country of origin. */
export const US_CITIZEN_NO = 'no'

/** Age at which a person no longer needs a parent or guardian on the file. */
const ADULT_AGE_MONTHS = 18 * 12

/** The id of the United States in dbo.Country (`SetupLimits.UnitedStatesCountryId`): the default country, whose zip code is 5 digits or ZIP+4. */
export const UNITED_STATES_COUNTRY_ID = '1'
const US_ZIP_PATTERN = /^\d{5}(-\d{4})?$/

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
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required.',
  zipCodeRequired: 'Zip Code Is Required.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  guardianNameRequired: 'Parent Or Guardian Name Is Required For An Applicant Under 18.',
  guardianEmailRequired: 'Parent Or Guardian Email Is Required For An Applicant Under 18.',
  guardianPhoneRequired: 'Parent Or Guardian Phone Is Required For An Applicant Under 18.',
  sponsorRequired: 'Sponsor Is Required.',
  pathRequired: 'Path Is Required.',
  startYearRequired: 'Start Year Is Required.',
  educationRequired: 'Add At Least One School.',
  educationTooMany: `Add At Most ${String(ADMISSIONS_FIELD_LIMITS.educationRows)} Schools.`,
  schoolRequired: 'School Is Required.',
  programRequired: 'Program Is Required.',
  yearsRequired: 'Years Are Required.',
  yearsInvalid: 'Enter The Years As 2020 Or 2020-2024.',
  startingStageRequired: 'Starting Stage Is Required.',
  startingReasonRequired: 'A Reason Is Required To Start In Another Stage.',
  startDateRequired: 'Start Date Is Required.',
  stageRequired: 'Starting Stage Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  reasonRequired: 'Reason Is Required.',
  noteRequired: 'Note Is Required.',
  fileRequired: 'File Is Required.',
  originCountryRequired: 'Country Of Origin Is Required.',
} as const)

/** True when a person born on `dateOfBirth` is under 18 on `today` (both `yyyy-MM-dd`). */
export const isUnder18 = (dateOfBirth: string, today: string): boolean => dateOfBirth !== '' && shiftIsoDate(dateOfBirth, ADULT_AGE_MONTHS) > today

const required = (limit: number, message: string) => z.string().trim().min(1, message).max(limit)
const optionalPhone = z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), ADMISSIONS_MESSAGES.phoneInvalid)

const educationSchema = z.object({
  school: required(ADMISSIONS_FIELD_LIMITS.school, ADMISSIONS_MESSAGES.schoolRequired),
  program: required(ADMISSIONS_FIELD_LIMITS.program, ADMISSIONS_MESSAGES.programRequired),
  years: z.string().trim().min(1, ADMISSIONS_MESSAGES.yearsRequired).max(ADMISSIONS_FIELD_LIMITS.years).refine((value) => value === '' || YEARS_PATTERN.test(value), ADMISSIONS_MESSAGES.yearsInvalid),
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
  countryId: z.string().min(1, ADMISSIONS_MESSAGES.countryRequired),
  stateId: z.string().min(1, ADMISSIONS_MESSAGES.stateRequired),
  zipCode: required(ADMISSIONS_FIELD_LIMITS.zip, ADMISSIONS_MESSAGES.zipCodeRequired),
  parish: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.parish),
  guardianName: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.contact),
  guardianEmail: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, ADMISSIONS_MESSAGES.emailInvalid),
  guardianPhone: optionalPhone,
  parishCity: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.city),
  parishPastor: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.contact),
  parishPhone: optionalPhone,
  fatherName: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.contact),
  fatherOccupation: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.occupation),
  fatherPhone: optionalPhone,
  fatherEmail: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, ADMISSIONS_MESSAGES.emailInvalid),
  motherName: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.contact),
  motherOccupation: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.occupation),
  motherPhone: optionalPhone,
  motherEmail: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, ADMISSIONS_MESSAGES.emailInvalid),
  usCitizen: z.string(),
  originCountryId: z.string(),
  ethnicity: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.ethnicity),
  sponsorId: z.string().min(1, ADMISSIONS_MESSAGES.sponsorRequired),
  sponsorContact: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.contact),
  path: z.string().min(1, ADMISSIONS_MESSAGES.pathRequired),
  startYear: z.string().min(1, ADMISSIONS_MESSAGES.startYearRequired),
  education: z.array(educationSchema).min(1, ADMISSIONS_MESSAGES.educationRequired).max(ADMISSIONS_FIELD_LIMITS.educationRows, ADMISSIONS_MESSAGES.educationTooMany),
  priorFormation: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.priorFormation),
  startingStageOther: z.boolean(),
  startingStage: z.string(),
  startingStageReason: z.string().trim().max(ADMISSIONS_FIELD_LIMITS.reason),
}).superRefine((values, context) => {
  if (values.countryId === UNITED_STATES_COUNTRY_ID && values.zipCode !== '' && !US_ZIP_PATTERN.test(values.zipCode)) {
    context.addIssue({ code: 'custom', path: ['zipCode'], message: ADMISSIONS_MESSAGES.zipInvalidUnitedStates })
  }
  if (values.usCitizen === US_CITIZEN_NO && values.originCountryId === '') {
    context.addIssue({ code: 'custom', path: ['originCountryId'], message: ADMISSIONS_MESSAGES.originCountryRequired })
  }
  if (isUnder18(values.dateOfBirth, today)) {
    if (values.guardianName === '') context.addIssue({ code: 'custom', path: ['guardianName'], message: ADMISSIONS_MESSAGES.guardianNameRequired })
    if (values.guardianEmail === '') context.addIssue({ code: 'custom', path: ['guardianEmail'], message: ADMISSIONS_MESSAGES.guardianEmailRequired })
    if (values.guardianPhone === '') context.addIssue({ code: 'custom', path: ['guardianPhone'], message: ADMISSIONS_MESSAGES.guardianPhoneRequired })
  }
  if (values.startingStageOther && values.path !== String(PATH_MINOR)) {
    if (values.startingStage === '') context.addIssue({ code: 'custom', path: ['startingStage'], message: ADMISSIONS_MESSAGES.startingStageRequired })
    if (values.startingStageReason === '') context.addIssue({ code: 'custom', path: ['startingStageReason'], message: ADMISSIONS_MESSAGES.startingReasonRequired })
  }
})

export const acceptSchema = z.object({
  startDate: z.string().min(1, ADMISSIONS_MESSAGES.startDateRequired),
  stage: z.string().min(1, ADMISSIONS_MESSAGES.stageRequired),
  yearLevel: z.string().min(1, ADMISSIONS_MESSAGES.yearLevelRequired),
  formatorId: z.string(),
})

export const returnSchema = z.object({ reason: required(ADMISSIONS_FIELD_LIMITS.returnReason, ADMISSIONS_MESSAGES.reasonRequired) })

export const noteSchema = z.object({ reason: required(ADMISSIONS_FIELD_LIMITS.note, ADMISSIONS_MESSAGES.noteRequired) })

export const fileSchema = z.object({ files: z.array(z.instanceof(File)).min(1, ADMISSIONS_MESSAGES.fileRequired) })
