import { z } from 'zod'

/** Field sizes and ranges of Settings (`SetupLimits` of the Seminary API); the API validator is authoritative. */
export const SETTINGS_FIELD_LIMITS = Object.freeze({
  yearLevelName: 60, grade: 10, description: 100, value: 150,
  creditsMin: 0, creditsMax: 200, retentionMin: 1, retentionMax: 50,
} as const)

export const SETTINGS_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  yearLevelRequired: 'Year Level Is Required.',
  stageRequired: 'Stage Is Required.',
  gradeRequired: 'Grade Is Required.',
  philosophyRequired: 'Philosophy Credit Hours Are Required.',
  theologyRequired: 'Undergraduate Theology Credit Hours Are Required.',
  creditsRange: `Enter ${String(SETTINGS_FIELD_LIMITS.creditsMin)} To ${String(SETTINGS_FIELD_LIMITS.creditsMax)} Credit Hours.`,
  retentionRequired: 'Retention Years Are Required.',
  retentionRange: `Enter ${String(SETTINGS_FIELD_LIMITS.retentionMin)} To ${String(SETTINGS_FIELD_LIMITS.retentionMax)} Years.`,
} as const)

const name = (limit: number, required: string = SETTINGS_MESSAGES.nameRequired) => z.string().trim().min(1, required).max(limit)

export const yearLevelSchema = z.object({ name: name(SETTINGS_FIELD_LIMITS.yearLevelName, SETTINGS_MESSAGES.yearLevelRequired), stage: z.string().min(1, SETTINGS_MESSAGES.stageRequired) })

export const gradeSchema = z.object({
  grade: z.string().trim().min(1, SETTINGS_MESSAGES.gradeRequired).max(SETTINGS_FIELD_LIMITS.grade),
  description: z.string().trim().max(SETTINGS_FIELD_LIMITS.description),
  passing: z.boolean(),
})

export const nameSchema = z.object({ name: name(SETTINGS_FIELD_LIMITS.value) })

export const reasonSchema = z.object({ name: name(SETTINGS_FIELD_LIMITS.value), appliesTo: z.array(z.string()) })

const credits = (required: string) => z.number({ error: required }).min(SETTINGS_FIELD_LIMITS.creditsMin, SETTINGS_MESSAGES.creditsRange).max(SETTINGS_FIELD_LIMITS.creditsMax, SETTINGS_MESSAGES.creditsRange)

export const prerequisiteSchema = z.object({
  philosophyCredits: credits(SETTINGS_MESSAGES.philosophyRequired).optional().refine((value) => value !== undefined, SETTINGS_MESSAGES.philosophyRequired),
  theologyCredits: credits(SETTINGS_MESSAGES.theologyRequired).optional().refine((value) => value !== undefined, SETTINGS_MESSAGES.theologyRequired),
})

export const retentionSchema = z.object({
  retentionYears: z.number().int(SETTINGS_MESSAGES.retentionRange).min(SETTINGS_FIELD_LIMITS.retentionMin, SETTINGS_MESSAGES.retentionRange).max(SETTINGS_FIELD_LIMITS.retentionMax, SETTINGS_MESSAGES.retentionRange)
    .optional().refine((value) => value !== undefined, SETTINGS_MESSAGES.retentionRequired),
})
