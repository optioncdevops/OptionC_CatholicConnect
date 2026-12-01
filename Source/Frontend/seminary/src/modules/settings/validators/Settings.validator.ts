import { z } from 'zod'

/** Field sizes and ranges of Settings (the seminary's lookup columns); the API validator is authoritative. */
export const SETTINGS_FIELD_LIMITS = Object.freeze({
  name: 100, grade: 5, description: 100, address: 200, email: 255, criteria: 2000,
  creditsMin: 0, creditsMax: 200, retentionMin: 1, retentionMax: 10,
} as const)

const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

export const SETTINGS_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  stageRequired: 'Stage Is Required.',
  gradeRequired: 'Grade Is Required.',
  descriptionRequired: 'Description Is Required.',
  appliesToRequired: 'Choose At Least One Use.',
  siteTypeRequired: 'Site Type Is Required.',
  addressRequired: 'Address Is Required.',
  supervisorRequired: 'Supervisor Name Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  philosophyRequired: 'Philosophy Credit Hours Are Required.',
  theologyRequired: 'Undergraduate Theology Credit Hours Are Required.',
  creditsRange: `Enter ${String(SETTINGS_FIELD_LIMITS.creditsMin)} To ${String(SETTINGS_FIELD_LIMITS.creditsMax)} Credit Hours.`,
  retentionRequired: 'Retention Years Are Required.',
  retentionRange: `Enter ${String(SETTINGS_FIELD_LIMITS.retentionMin)} To ${String(SETTINGS_FIELD_LIMITS.retentionMax)} Years.`,
  criteriaRequired: 'Enter At Least One Criterion.',
} as const)

const name = z.string().trim().min(1, SETTINGS_MESSAGES.nameRequired).max(SETTINGS_FIELD_LIMITS.name)

export const yearLevelSchema = z.object({ name, stage: z.string().min(1, SETTINGS_MESSAGES.stageRequired) })

export const gradeSchema = z.object({
  grade: z.string().trim().min(1, SETTINGS_MESSAGES.gradeRequired).max(SETTINGS_FIELD_LIMITS.grade),
  description: z.string().trim().min(1, SETTINGS_MESSAGES.descriptionRequired).max(SETTINGS_FIELD_LIMITS.description),
  passing: z.boolean(),
})

export const nameSchema = z.object({ name })

export const reasonSchema = z.object({ name, appliesTo: z.array(z.string()).min(1, SETTINGS_MESSAGES.appliesToRequired) })

export const siteSchema = z.object({
  name,
  type: z.string().min(1, SETTINGS_MESSAGES.siteTypeRequired),
  address: z.string().trim().min(1, SETTINGS_MESSAGES.addressRequired).max(SETTINGS_FIELD_LIMITS.address),
  supervisorName: z.string().trim().min(1, SETTINGS_MESSAGES.supervisorRequired).max(SETTINGS_FIELD_LIMITS.name),
  supervisorEmail: z.string().trim().max(SETTINGS_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, SETTINGS_MESSAGES.emailInvalid),
  supervisorPhone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), SETTINGS_MESSAGES.phoneInvalid),
  usesParishPortal: z.boolean(),
  approvedForSponsorIds: z.array(z.string()),
})

const credits = (required: string) => z.number({ error: required }).int(SETTINGS_MESSAGES.creditsRange).min(SETTINGS_FIELD_LIMITS.creditsMin, SETTINGS_MESSAGES.creditsRange).max(SETTINGS_FIELD_LIMITS.creditsMax, SETTINGS_MESSAGES.creditsRange)

export const prerequisiteSchema = z.object({
  philosophyCredits: credits(SETTINGS_MESSAGES.philosophyRequired).optional().refine((value) => value !== undefined, SETTINGS_MESSAGES.philosophyRequired),
  theologyCredits: credits(SETTINGS_MESSAGES.theologyRequired).optional().refine((value) => value !== undefined, SETTINGS_MESSAGES.theologyRequired),
})

export const retentionSchema = z.object({
  retentionYears: z.number().int(SETTINGS_MESSAGES.retentionRange).min(SETTINGS_FIELD_LIMITS.retentionMin, SETTINGS_MESSAGES.retentionRange).max(SETTINGS_FIELD_LIMITS.retentionMax, SETTINGS_MESSAGES.retentionRange)
    .optional().refine((value) => value !== undefined, SETTINGS_MESSAGES.retentionRequired),
})

export const criteriaSchema = z.object({
  criteria: z.string().max(SETTINGS_FIELD_LIMITS.criteria).refine((value) => value.split('\n').some((line) => line.trim() !== ''), SETTINGS_MESSAGES.criteriaRequired),
})
