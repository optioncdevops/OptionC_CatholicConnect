import { z } from 'zod'
import { todayIsoDate } from '@app/utilities/dateFormat'

/** Field sizes and ranges of Internships (mirrors `InternshipLimits` of the Seminary API); the API validator is authoritative. */
export const INTERNSHIP_FIELD_LIMITS = Object.freeze({ siteName: 200, address: 200, name: 150, email: 256, phone: 30, goals: 2000, comment: 1000, hoursMin: 0, weeklyMax: 168 } as const)

const INTERNSHIP_MESSAGES = Object.freeze({
  seminarianRequired: 'Seminarian Is Required.',
  siteRequired: 'Site Is Required.',
  emailInvalid: 'Enter A Valid Email.',
  methodRequired: 'Evaluation Method Is Required.',
  startRequired: 'Start Date Is Required.',
  endRequired: 'End Date Is Required.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  weeklyRange: `Enter ${String(INTERNSHIP_FIELD_LIMITS.hoursMin)} To ${String(INTERNSHIP_FIELD_LIMITS.weeklyMax)} Hours A Week.`,
  siteNameRequired: 'Site Name Is Required.',
  siteTypeRequired: 'Site Type Is Required.',
  approvedByRequired: 'Approved By Is Required.',
  approvedOnRequired: 'Approved On Is Required.',
  approvedOnFuture: 'Approved On Cannot Be In The Future.',
  submittedByRequired: 'Submitted By Is Required.',
  commentRequired: 'Comment Is Required.',
} as const)

export const placementSchema = z.object({
  seminarianId: z.string().min(1, INTERNSHIP_MESSAGES.seminarianRequired),
  siteId: z.string().min(1, INTERNSHIP_MESSAGES.siteRequired),
  supervisorName: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.name),
  supervisorEmail: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.email).refine((value) => value === '' || z.email().safeParse(value).success, INTERNSHIP_MESSAGES.emailInvalid),
  supervisorPhone: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.phone),
  evaluationMethod: z.string().min(1, INTERNSHIP_MESSAGES.methodRequired),
  term: z.string(),
  start: z.string().min(1, INTERNSHIP_MESSAGES.startRequired),
  end: z.string().min(1, INTERNSHIP_MESSAGES.endRequired),
  hoursPerWeek: z.number().min(INTERNSHIP_FIELD_LIMITS.hoursMin, INTERNSHIP_MESSAGES.weeklyRange).max(INTERNSHIP_FIELD_LIMITS.weeklyMax, INTERNSHIP_MESSAGES.weeklyRange).optional(),
  goals: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.goals),
}).refine((values) => values.start === '' || values.end === '' || values.end >= values.start, { path: ['end'], message: INTERNSHIP_MESSAGES.endBeforeStart })

export const newSiteSchema = z.object({
  name: z.string().trim().min(1, INTERNSHIP_MESSAGES.siteNameRequired).max(INTERNSHIP_FIELD_LIMITS.siteName),
  placementTypeId: z.string().min(1, INTERNSHIP_MESSAGES.siteTypeRequired),
  address: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.address),
})

export const sponsorApprovalSchema = z.object({
  approvedBy: z.string().trim().min(1, INTERNSHIP_MESSAGES.approvedByRequired).max(INTERNSHIP_FIELD_LIMITS.name),
  approvedOn: z.string().min(1, INTERNSHIP_MESSAGES.approvedOnRequired).refine((value) => value === '' || value <= todayIsoDate(), INTERNSHIP_MESSAGES.approvedOnFuture),
})

export const supervisorEvaluationSchema = z.object({
  submittedByName: z.string().trim().min(1, INTERNSHIP_MESSAGES.submittedByRequired).max(INTERNSHIP_FIELD_LIMITS.name),
  overallComment: z.string().trim().max(INTERNSHIP_FIELD_LIMITS.goals),
  ratings: z.array(z.string()),
})

export const reviewSchema = z.object({
  comment: z.string().trim().min(1, INTERNSHIP_MESSAGES.commentRequired).max(INTERNSHIP_FIELD_LIMITS.comment),
  attachToEvaluation: z.boolean(),
})
