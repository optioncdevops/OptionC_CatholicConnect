import { z } from 'zod'

/** Limits of a school group: the legacy save accepts a name of at most 50 characters (its parameter; the column holds 100). The legacy API is authoritative. */
export const SCHOOL_GROUP_FIELD_LIMITS = Object.freeze({ name: 50 } as const)

/** The texts of the form rules (Title Case, rule F-17). */
export const SCHOOL_GROUP_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be At Most 50 Characters.',
  schoolsRequired: 'Select At Least One School.',
} as const)

/** The schema of the school group form: a name of 1 to 50 characters and at least one school; members are optional. */
export const schoolGroupSchema = z.object({
  name: z.string().trim().min(1, SCHOOL_GROUP_MESSAGES.nameRequired).max(SCHOOL_GROUP_FIELD_LIMITS.name, SCHOOL_GROUP_MESSAGES.nameTooLong),
  schools: z.array(z.string()).min(1, SCHOOL_GROUP_MESSAGES.schoolsRequired),
  members: z.array(z.string()),
})
