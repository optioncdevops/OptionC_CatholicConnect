import { z } from 'zod'

/**
 * Limits of a school group: the legacy save accepts a name of at most 50 characters (its parameter; the column holds 100), and the school and
 * member ids travel joined in a varchar(8000), so at most 727 of each fit (LegacyDioceseWriteLimits of the Diocese API, which is authoritative).
 */
export const SCHOOL_GROUP_FIELD_LIMITS = Object.freeze({ name: 50, schools: 727, members: 727 } as const)

/** The texts of the form rules (Title Case, rule F-17; the same texts as the Diocese API). */
export const SCHOOL_GROUP_MESSAGES = Object.freeze({
  nameRequired: 'Name Is Required.',
  nameTooLong: 'Name Must Be At Most 50 Characters.',
  schoolsRequired: 'Select At Least One School.',
  schoolsTooMany: 'Too Many Schools Were Selected.',
  membersTooMany: 'Too Many Group Members Were Selected.',
} as const)

/** The schema of the school group form: a name of 1 to 50 characters, 1 to 727 schools and at most 727 members. */
export const schoolGroupSchema = z.object({
  name: z.string().trim().min(1, SCHOOL_GROUP_MESSAGES.nameRequired).max(SCHOOL_GROUP_FIELD_LIMITS.name, SCHOOL_GROUP_MESSAGES.nameTooLong),
  schools: z.array(z.string()).min(1, SCHOOL_GROUP_MESSAGES.schoolsRequired).max(SCHOOL_GROUP_FIELD_LIMITS.schools, SCHOOL_GROUP_MESSAGES.schoolsTooMany),
  members: z.array(z.string()).max(SCHOOL_GROUP_FIELD_LIMITS.members, SCHOOL_GROUP_MESSAGES.membersTooMany),
})
