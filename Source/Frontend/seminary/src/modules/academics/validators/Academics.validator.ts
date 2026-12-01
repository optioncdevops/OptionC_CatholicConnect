import { z } from 'zod'

/** Field sizes and ranges of Academics (the course and grade columns); the API validator is authoritative. */
export const ACADEMICS_FIELD_LIMITS = Object.freeze({ code: 12, title: 150, comment: 250, creditsMin: 0, creditsMax: 12, year: 9 } as const)

const CODE_PATTERN = /^[A-Z]{2,5} \d{3}[A-Z]?$/
const YEAR_PATTERN = /^\d{4}-\d{4}$/

export const ACADEMICS_MESSAGES = Object.freeze({
  yearRequired: 'Academic Year Is Required.',
  yearInvalid: 'Enter The Academic Year As 2026-2027.',
  termRequired: 'Term Is Required.',
  startRequired: 'Start Date Is Required.',
  endRequired: 'End Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  codeRequired: 'Course Code Is Required.',
  codeInvalid: 'Enter The Course Code As PHIL 301.',
  titleRequired: 'Course Title Is Required.',
  areaRequired: 'Area Is Required.',
  creditsRequired: 'Credit Hours Are Required.',
  creditsRange: `Enter ${String(ACADEMICS_FIELD_LIMITS.creditsMin)} To ${String(ACADEMICS_FIELD_LIMITS.creditsMax)} Credit Hours.`,
  facultyRequired: 'Faculty Is Required.',
  yearLevelsRequired: 'Choose At Least One Year Level.',
  yearLevelRequired: 'Year Level Is Required.',
  seminariansRequired: 'Choose At Least One Seminarian.',
  commentTooLong: `A Comment Can Be At Most ${String(ACADEMICS_FIELD_LIMITS.comment)} Characters.`,
} as const)

export const semesterSchema = z.object({
  year: z.string().trim().min(1, ACADEMICS_MESSAGES.yearRequired).refine((value) => value === '' || YEAR_PATTERN.test(value), ACADEMICS_MESSAGES.yearInvalid),
  term: z.string().min(1, ACADEMICS_MESSAGES.termRequired),
  start: z.string().min(1, ACADEMICS_MESSAGES.startRequired),
  end: z.string().min(1, ACADEMICS_MESSAGES.endRequired),
}).refine((values) => values.start === '' || values.end === '' || values.end >= values.start, { path: ['end'], message: ACADEMICS_MESSAGES.endBeforeStart })

export const courseSchema = z.object({
  code: z.string().trim().min(1, ACADEMICS_MESSAGES.codeRequired).max(ACADEMICS_FIELD_LIMITS.code).refine((value) => value === '' || CODE_PATTERN.test(value), ACADEMICS_MESSAGES.codeInvalid),
  title: z.string().trim().min(1, ACADEMICS_MESSAGES.titleRequired).max(ACADEMICS_FIELD_LIMITS.title),
  area: z.string().min(1, ACADEMICS_MESSAGES.areaRequired),
  credits: z.number().int(ACADEMICS_MESSAGES.creditsRange).min(ACADEMICS_FIELD_LIMITS.creditsMin, ACADEMICS_MESSAGES.creditsRange).max(ACADEMICS_FIELD_LIMITS.creditsMax, ACADEMICS_MESSAGES.creditsRange)
    .optional().refine((value) => value !== undefined, ACADEMICS_MESSAGES.creditsRequired),
  facultyId: z.string().min(1, ACADEMICS_MESSAGES.facultyRequired),
  yearLevels: z.array(z.string()).min(1, ACADEMICS_MESSAGES.yearLevelsRequired),
})

export const enrollSchema = z.object({
  mode: z.string(),
  yearLevel: z.string(),
  seminarianIds: z.array(z.string()),
}).superRefine((values, context) => {
  if (values.mode === 'yearLevel' && values.yearLevel === '') context.addIssue({ code: 'custom', path: ['yearLevel'], message: ACADEMICS_MESSAGES.yearLevelRequired })
  if (values.mode === 'pick' && values.seminarianIds.length === 0) context.addIssue({ code: 'custom', path: ['seminarianIds'], message: ACADEMICS_MESSAGES.seminariansRequired })
})

/** The comment of a grade line: at most the column size (Enter Grades checks it before saving). */
export const isCommentTooLong = (comment: string): boolean => comment.length > ACADEMICS_FIELD_LIMITS.comment
