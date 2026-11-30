import { z } from 'zod'

/** Field sizes and ranges of a placement; the API validator is authoritative. */
export const INTERNSHIP_FIELD_LIMITS = Object.freeze({ name: 100, email: 255, address: 200, goals: 1000, comment: 1000, attachment: 255, hoursMin: 1, weeklyMax: 60, totalMax: 2000 } as const)

const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

export const INTERNSHIP_MESSAGES = Object.freeze({
  seminarianRequired: 'Seminarian Is Required.',
  siteRequired: 'Site Is Required.',
  supervisorRequired: 'Supervisor Name Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  phoneInvalid: 'Enter A Valid Phone Number.',
  channelRequired: 'Supervisor Channel Is Required.',
  termRequired: 'Term Is Required.',
  startRequired: 'Start Date Is Required.',
  endRequired: 'End Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  weeklyRequired: 'Weekly Hours Target Is Required.',
  weeklyRange: `Enter ${String(INTERNSHIP_FIELD_LIMITS.hoursMin)} To ${String(INTERNSHIP_FIELD_LIMITS.weeklyMax)} Hours A Week.`,
  totalRequired: 'Total Hours Target Is Required.',
  totalRange: `Enter ${String(INTERNSHIP_FIELD_LIMITS.hoursMin)} To ${String(INTERNSHIP_FIELD_LIMITS.totalMax)} Hours.`,
  siteNameRequired: 'Site Name Is Required.',
  siteTypeRequired: 'Site Type Is Required.',
  addressRequired: 'Address Is Required.',
  commentRequired: 'Comment Is Required.',
  attachmentRequired: 'File Name Or Link Is Required.',
} as const)

const hours = (max: number, range: string, required: string) =>
  z.number().int(range).min(INTERNSHIP_FIELD_LIMITS.hoursMin, range).max(max, range).optional().refine((value) => value !== undefined, required)

export const placementSchema = z.object({
  seminarianId: z.string().min(1, INTERNSHIP_MESSAGES.seminarianRequired),
  siteId: z.string().min(1, INTERNSHIP_MESSAGES.siteRequired),
  supervisorName: z.string().trim().min(1, INTERNSHIP_MESSAGES.supervisorRequired).max(INTERNSHIP_FIELD_LIMITS.name),
  supervisorEmail: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, INTERNSHIP_MESSAGES.emailInvalid),
  supervisorPhone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), INTERNSHIP_MESSAGES.phoneInvalid),
  channel: z.string().min(1, INTERNSHIP_MESSAGES.channelRequired),
  term: z.string().min(1, INTERNSHIP_MESSAGES.termRequired),
  start: z.string().min(1, INTERNSHIP_MESSAGES.startRequired),
  end: z.string().min(1, INTERNSHIP_MESSAGES.endRequired),
  weeklyTarget: hours(INTERNSHIP_FIELD_LIMITS.weeklyMax, INTERNSHIP_MESSAGES.weeklyRange, INTERNSHIP_MESSAGES.weeklyRequired),
  totalTarget: hours(INTERNSHIP_FIELD_LIMITS.totalMax, INTERNSHIP_MESSAGES.totalRange, INTERNSHIP_MESSAGES.totalRequired),
  goals: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.goals),
}).refine((values) => values.start === '' || values.end === '' || values.end >= values.start, { path: ['end'], message: INTERNSHIP_MESSAGES.endBeforeStart })

export const newSiteSchema = z.object({
  name: z.string().trim().min(1, INTERNSHIP_MESSAGES.siteNameRequired).max(INTERNSHIP_FIELD_LIMITS.name),
  type: z.string().min(1, INTERNSHIP_MESSAGES.siteTypeRequired),
  address: z.string().trim().min(1, INTERNSHIP_MESSAGES.addressRequired).max(INTERNSHIP_FIELD_LIMITS.address),
})

export const reviewSchema = z.object({
  comment: z.string().trim().min(1, INTERNSHIP_MESSAGES.commentRequired).max(INTERNSHIP_FIELD_LIMITS.comment),
  attachToEvaluation: z.boolean(),
})

export const attachSchema = z.object({ attachment: z.string().trim().min(1, INTERNSHIP_MESSAGES.attachmentRequired).max(INTERNSHIP_FIELD_LIMITS.attachment) })
