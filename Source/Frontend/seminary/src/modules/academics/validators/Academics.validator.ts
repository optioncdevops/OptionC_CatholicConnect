import { z } from 'zod'

/** Field sizes and ranges of Academics (mirrors `AcademicsLimits` of the Seminary API); the API validator is authoritative. */
export const ACADEMICS_FIELD_LIMITS = Object.freeze({ code: 20, title: 200, comment: 500, creditsMin: 0, creditsMax: 99.9 } as const)

export const ACADEMICS_MESSAGES = Object.freeze({
  yearRequired: 'Academic Year Is Required.',
  termRequired: 'Term Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  codeRequired: 'Course Code Is Required.',
  titleRequired: 'Course Title Is Required.',
  areaRequired: 'Area Is Required.',
  creditsRequired: 'Credit Hours Are Required.',
  creditsRange: `Enter ${String(ACADEMICS_FIELD_LIMITS.creditsMin)} To ${String(ACADEMICS_FIELD_LIMITS.creditsMax)} Credit Hours.`,
  yearLevelRequired: 'Year Level Is Required.',
  seminariansRequired: 'Choose At Least One Seminarian.',
  commentTooLong: `A Comment Can Be At Most ${String(ACADEMICS_FIELD_LIMITS.comment)} Characters.`,
} as const)

export const semesterSchema = z.object({
  academicYearId: z.string().min(1, ACADEMICS_MESSAGES.yearRequired),
  term: z.string().min(1, ACADEMICS_MESSAGES.termRequired),
  start: z.string(),
  end: z.string(),
}).refine((values) => values.start === '' || values.end === '' || values.end >= values.start, { path: ['end'], message: ACADEMICS_MESSAGES.endBeforeStart })

export const courseSchema = z.object({
  code: z.string().trim().min(1, ACADEMICS_MESSAGES.codeRequired).max(ACADEMICS_FIELD_LIMITS.code),
  title: z.string().trim().min(1, ACADEMICS_MESSAGES.titleRequired).max(ACADEMICS_FIELD_LIMITS.title),
  areaId: z.string().min(1, ACADEMICS_MESSAGES.areaRequired),
  credits: z.number().min(ACADEMICS_FIELD_LIMITS.creditsMin, ACADEMICS_MESSAGES.creditsRange).max(ACADEMICS_FIELD_LIMITS.creditsMax, ACADEMICS_MESSAGES.creditsRange)
    .optional().refine((value) => value !== undefined, ACADEMICS_MESSAGES.creditsRequired),
  facultyId: z.string(),
})

export const enrollSchema = z.object({
  mode: z.string(),
  yearLevelId: z.string(),
  seminarianIds: z.array(z.string()),
}).superRefine((values, context) => {
  if (values.mode === 'yearLevel' && values.yearLevelId === '') context.addIssue({ code: 'custom', path: ['yearLevelId'], message: ACADEMICS_MESSAGES.yearLevelRequired })
  if (values.mode === 'pick' && values.seminarianIds.length === 0) context.addIssue({ code: 'custom', path: ['seminarianIds'], message: ACADEMICS_MESSAGES.seminariansRequired })
})

/** The comment of a grade line: at most the column size (Enter Grades checks it before saving). */
export const isCommentTooLong = (comment: string): boolean => comment.length > ACADEMICS_FIELD_LIMITS.comment
