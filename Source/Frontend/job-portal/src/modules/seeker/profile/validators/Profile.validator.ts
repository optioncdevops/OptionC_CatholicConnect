import { z } from 'zod'
import { isoYear, monthStartIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'

/** The limits of the seeker profile (phase JP3 decisions D3-4 and D3-5, the columns of the `JobPortal.Profile*` tables); the API validator and the SQL procedure are authoritative. */
export const PROFILE_FIELD_LIMITS = Object.freeze({
  headline: 150,
  about: 2000,
  experiencesMax: 20,
  experienceTitle: 150,
  experienceOrganization: 150,
  experienceLocation: 150,
  description: 2000,
  educationMax: 10,
  school: 150,
  qualification: 150,
  field: 150,
  /** The first year an education row may name. */
  yearMin: 1950,
  /** How many years after this one an education row may name (a course that ends later). */
  yearsAhead: 10,
  certificationsMax: 20,
  certificationName: 150,
  certificationIssuer: 150,
  certificationLink: 500,
  skillsMax: 50,
  languagesMax: 10,
  languageName: 50,
} as const)

/** The texts of the profile forms: the texts the API sends for the same rules (sentence case, backend rule 0.27), the limits taken from `PROFILE_FIELD_LIMITS`. */
export const PROFILE_MESSAGES = Object.freeze({
  headlineTooLong: `Headline must be at most ${String(PROFILE_FIELD_LIMITS.headline)} characters.`,
  aboutTooLong: `About must be at most ${String(PROFILE_FIELD_LIMITS.about)} characters.`,
  experiencesTooMany: `Add at most ${String(PROFILE_FIELD_LIMITS.experiencesMax)} experiences.`,
  experienceTitleRequired: `Job title is required and must be at most ${String(PROFILE_FIELD_LIMITS.experienceTitle)} characters.`,
  experienceOrganizationRequired: `Organization is required and must be at most ${String(PROFILE_FIELD_LIMITS.experienceOrganization)} characters.`,
  experienceLocationTooLong: `Location must be at most ${String(PROFILE_FIELD_LIMITS.experienceLocation)} characters.`,
  startMonthRequired: 'Start month is required.',
  endMonthBeforeStart: 'End month must not be before the start month.',
  descriptionTooLong: `Description must be at most ${String(PROFILE_FIELD_LIMITS.description)} characters.`,
  educationTooMany: `Add at most ${String(PROFILE_FIELD_LIMITS.educationMax)} education entries.`,
  schoolRequired: `School is required and must be at most ${String(PROFILE_FIELD_LIMITS.school)} characters.`,
  qualificationTooLong: `Qualification must be at most ${String(PROFILE_FIELD_LIMITS.qualification)} characters.`,
  fieldTooLong: `Field of study must be at most ${String(PROFILE_FIELD_LIMITS.field)} characters.`,
  yearInvalid: `Year must be between ${String(PROFILE_FIELD_LIMITS.yearMin)} and ${String(PROFILE_FIELD_LIMITS.yearsAhead)} years from now.`,
  endYearBeforeStart: 'End year must not be before the start year.',
  certificationsTooMany: `Add at most ${String(PROFILE_FIELD_LIMITS.certificationsMax)} certifications.`,
  certificationNameRequired: `Certification name is required and must be at most ${String(PROFILE_FIELD_LIMITS.certificationName)} characters.`,
  certificationIssuerTooLong: `Issuer must be at most ${String(PROFILE_FIELD_LIMITS.certificationIssuer)} characters.`,
  expiresBeforeIssued: 'Expiry month must not be before the issued month.',
  certificationLinkInvalid: `The link must be an https address of at most ${String(PROFILE_FIELD_LIMITS.certificationLink)} characters.`,
  skillsInvalid: `Choose at most ${String(PROFILE_FIELD_LIMITS.skillsMax)} skills from the list, each once.`,
  languagesTooMany: `Add at most ${String(PROFILE_FIELD_LIMITS.languagesMax)} languages.`,
  languageNameRequired: `Language is required and must be at most ${String(PROFILE_FIELD_LIMITS.languageName)} characters.`,
  languageLevelRequired: 'Level is required.',
  languagesNotUnique: 'Each language can be added only once.',
} as const)

/** The help texts of the profile forms that state a limit, built from `PROFILE_FIELD_LIMITS` (body text, sentence case). */
export const PROFILE_HINTS = Object.freeze({
  experiences: `Up to ${String(PROFILE_FIELD_LIMITS.experiencesMax)} experiences. Leave the end month empty for your current role; only the month of a date is kept.`,
  education: `Up to ${String(PROFILE_FIELD_LIMITS.educationMax)} entries.`,
  certifications: `Up to ${String(PROFILE_FIELD_LIMITS.certificationsMax)} certifications; only the month of a date is kept.`,
  skills: `Search the list and choose up to ${String(PROFILE_FIELD_LIMITS.skillsMax)} skills.`,
  languages: `Up to ${String(PROFILE_FIELD_LIMITS.languagesMax)} languages, each once.`,
  badges: 'Badges come from our records. They are hidden until you show them; employers see only the badges you show.',
  plainText: 'Plain text; line breaks are kept.',
} as const)

/** An absolute https address (the API checks the same with `Uri` and the https scheme). */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#][^\s]*$/i

/** The last year an education row may name: this year plus `yearsAhead`. */
export const lastEducationYear = (): number => (isoYear(todayIsoDate()) ?? PROFILE_FIELD_LIMITS.yearMin) + PROFILE_FIELD_LIMITS.yearsAhead

/** A required text of at most `max` characters, one message for both. */
const requiredText = (max: number, message: string) => z.string().trim().min(1, message).max(max, message)

/** An optional text of at most `max` characters. */
const optionalText = (max: number, message: string) => z.string().trim().max(max, message)

/** True when an optional year select holds nothing or a year from `yearMin` to `lastEducationYear()`. */
const yearOk = (value: string): boolean => {
  if (value === '') return true
  const year = toPositiveInt(value)
  return year !== undefined && year >= PROFILE_FIELD_LIMITS.yearMin && year <= lastEducationYear()
}

/** True when the later month (`yyyy-MM-dd`, month kept) is empty or not before the earlier one. */
const monthNotBefore = (earlier: string, later: string): boolean => earlier === '' || later === '' || monthStartIsoDate(later) >= monthStartIsoDate(earlier)

/** The Summary form: headline and about, both optional plain text. */
export const profileSummarySchema = z.object({
  headline: optionalText(PROFILE_FIELD_LIMITS.headline, PROFILE_MESSAGES.headlineTooLong),
  about: optionalText(PROFILE_FIELD_LIMITS.about, PROFILE_MESSAGES.aboutTooLong),
})

/** One experience: title and organization required, start month required, end month empty (current) or not before the start. */
const experienceSchema = z
  .object({
    title: requiredText(PROFILE_FIELD_LIMITS.experienceTitle, PROFILE_MESSAGES.experienceTitleRequired),
    organization: requiredText(PROFILE_FIELD_LIMITS.experienceOrganization, PROFILE_MESSAGES.experienceOrganizationRequired),
    location: optionalText(PROFILE_FIELD_LIMITS.experienceLocation, PROFILE_MESSAGES.experienceLocationTooLong),
    startMonth: z.string().min(1, PROFILE_MESSAGES.startMonthRequired),
    endMonth: z.string(),
    description: optionalText(PROFILE_FIELD_LIMITS.description, PROFILE_MESSAGES.descriptionTooLong),
  })
  .superRefine((v, ctx) => {
    if (!monthNotBefore(v.startMonth, v.endMonth)) ctx.addIssue({ code: 'custom', path: ['endMonth'], message: PROFILE_MESSAGES.endMonthBeforeStart })
  })

/** The Experience form: at most `experiencesMax` rows. */
export const profileExperiencesSchema = z.object({ items: z.array(experienceSchema).max(PROFILE_FIELD_LIMITS.experiencesMax, PROFILE_MESSAGES.experiencesTooMany) })

/** One education row: the school required, the years optional within the range and the end not before the start. */
const educationSchema = z
  .object({
    school: requiredText(PROFILE_FIELD_LIMITS.school, PROFILE_MESSAGES.schoolRequired),
    qualification: optionalText(PROFILE_FIELD_LIMITS.qualification, PROFILE_MESSAGES.qualificationTooLong),
    field: optionalText(PROFILE_FIELD_LIMITS.field, PROFILE_MESSAGES.fieldTooLong),
    educationLevelId: z.string(),
    startYear: z.string().refine(yearOk, PROFILE_MESSAGES.yearInvalid),
    endYear: z.string().refine(yearOk, PROFILE_MESSAGES.yearInvalid),
  })
  .superRefine((v, ctx) => {
    const start = toPositiveInt(v.startYear)
    const end = toPositiveInt(v.endYear)
    if (start !== undefined && end !== undefined && end < start) ctx.addIssue({ code: 'custom', path: ['endYear'], message: PROFILE_MESSAGES.endYearBeforeStart })
  })

/** The Education form: at most `educationMax` rows. */
export const profileEducationSchema = z.object({ items: z.array(educationSchema).max(PROFILE_FIELD_LIMITS.educationMax, PROFILE_MESSAGES.educationTooMany) })

/** One certification: the name required, the expiry not before the issue month, the link empty or https. */
const certificationSchema = z
  .object({
    name: requiredText(PROFILE_FIELD_LIMITS.certificationName, PROFILE_MESSAGES.certificationNameRequired),
    issuer: optionalText(PROFILE_FIELD_LIMITS.certificationIssuer, PROFILE_MESSAGES.certificationIssuerTooLong),
    issuedMonth: z.string(),
    expiresMonth: z.string(),
    link: z.string().trim().refine((value) => value === '' || (value.length <= PROFILE_FIELD_LIMITS.certificationLink && HTTPS_ADDRESS.test(value)), PROFILE_MESSAGES.certificationLinkInvalid),
    description: optionalText(PROFILE_FIELD_LIMITS.description, PROFILE_MESSAGES.descriptionTooLong),
  })
  .superRefine((v, ctx) => {
    if (!monthNotBefore(v.issuedMonth, v.expiresMonth)) ctx.addIssue({ code: 'custom', path: ['expiresMonth'], message: PROFILE_MESSAGES.expiresBeforeIssued })
  })

/** The Certifications form: at most `certificationsMax` rows. */
export const profileCertificationsSchema = z.object({ items: z.array(certificationSchema).max(PROFILE_FIELD_LIMITS.certificationsMax, PROFILE_MESSAGES.certificationsTooMany) })

/** True when every skill value is the id of a record (a positive whole number) and none is chosen twice. */
const skillIdsOk = (items: string[]): boolean => items.every((item) => toPositiveInt(item) !== undefined) && new Set(items).size === items.length

/** The Skills form: at most `skillsMax` ids of the fixed list, each once (a skill no longer listed may stay). */
export const profileSkillsSchema = z.object({
  skillIds: z.array(z.string()).refine((items) => items.length <= PROFILE_FIELD_LIMITS.skillsMax && skillIdsOk(items), PROFILE_MESSAGES.skillsInvalid),
})

/** One language: its name and a level. */
const languageSchema = z.object({
  name: requiredText(PROFILE_FIELD_LIMITS.languageName, PROFILE_MESSAGES.languageNameRequired),
  levelId: z.string().min(1, PROFILE_MESSAGES.languageLevelRequired),
})

/** The Languages form: at most `languagesMax` rows, each name once (case ignored). */
export const profileLanguagesSchema = z.object({
  items: z
    .array(languageSchema)
    .max(PROFILE_FIELD_LIMITS.languagesMax, PROFILE_MESSAGES.languagesTooMany)
    .refine((items) => new Set(items.map((item) => item.name.trim().toLowerCase())).size === items.length, PROFILE_MESSAGES.languagesNotUnique),
})

/** The Verified Badges form: a Show choice per badge (nothing to check beyond the switch). */
export const profileBadgesSchema = z.object({
  items: z.array(z.object({ kind: z.number(), sourceId: z.number(), label: z.string(), isShown: z.boolean() })),
})
