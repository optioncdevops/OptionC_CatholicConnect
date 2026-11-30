import { z } from 'zod'

/** Field sizes and ranges of the seminarian's own forms; the API validator is authoritative. */
export const MY_PORTAL_FIELD_LIMITS = Object.freeze({
  dates: 60, activities: 500, reflection: 1000, letter: 2000, letterMin: 20, name: 150, narrative: 1000, goals: 1000, response: 1000,
  weekMin: 1, weekMax: 52, hoursMin: 1, hoursMax: 80,
} as const)

export const MY_PORTAL_MESSAGES = Object.freeze({
  weekRequired: 'Week Is Required.',
  weekRange: `Enter A Week From ${String(MY_PORTAL_FIELD_LIMITS.weekMin)} To ${String(MY_PORTAL_FIELD_LIMITS.weekMax)}.`,
  datesRequired: 'Dates Are Required.',
  hoursRequired: 'Hours Are Required.',
  hoursRange: `Enter ${String(MY_PORTAL_FIELD_LIMITS.hoursMin)} To ${String(MY_PORTAL_FIELD_LIMITS.hoursMax)} Hours.`,
  activitiesRequired: 'Activities Are Required.',
  plannedRequired: 'Planned Date Is Required.',
  plannedPast: 'Planned Date Must Be After Today.',
  letterRequired: 'Petition Letter Is Required.',
  letterShort: `Petition Letter Needs At Least ${String(MY_PORTAL_FIELD_LIMITS.letterMin)} Characters.`,
  agreeRequired: 'Tick The Box To Give Your Consent.',
  typedNameRequired: 'Type Your Full Name.',
  typedNameMismatch: 'Type Your Full Name Exactly As Shown.',
  signedOnRequired: 'Date Is Required.',
  ratingRequired: 'Rating Is Required.',
  narrativeRequired: 'Narrative Is Required.',
  goalsRequired: 'Goals Review Is Required.',
  responseRequired: 'A Response Is Required To Refuse To Sign.',
} as const)

export const weeklyLogSchema = z.object({
  week: z.number({ error: MY_PORTAL_MESSAGES.weekRequired }).int(MY_PORTAL_MESSAGES.weekRange).min(MY_PORTAL_FIELD_LIMITS.weekMin, MY_PORTAL_MESSAGES.weekRange).max(MY_PORTAL_FIELD_LIMITS.weekMax, MY_PORTAL_MESSAGES.weekRange)
    .optional().refine((value) => value !== undefined, MY_PORTAL_MESSAGES.weekRequired),
  dates: z.string().trim().min(1, MY_PORTAL_MESSAGES.datesRequired).max(MY_PORTAL_FIELD_LIMITS.dates),
  hours: z.number({ error: MY_PORTAL_MESSAGES.hoursRequired }).min(MY_PORTAL_FIELD_LIMITS.hoursMin, MY_PORTAL_MESSAGES.hoursRange).max(MY_PORTAL_FIELD_LIMITS.hoursMax, MY_PORTAL_MESSAGES.hoursRange)
    .optional().refine((value) => value !== undefined, MY_PORTAL_MESSAGES.hoursRequired),
  activities: z.string().trim().min(1, MY_PORTAL_MESSAGES.activitiesRequired).max(MY_PORTAL_FIELD_LIMITS.activities),
  reflection: z.string().trim().max(MY_PORTAL_FIELD_LIMITS.reflection),
})

/** A petition; `today` is the prototype's today (the planned date must be later). */
export const petitionSchema = (today: string) => z.object({
  plannedDate: z.string().min(1, MY_PORTAL_MESSAGES.plannedRequired).refine((value) => value === '' || value > today, MY_PORTAL_MESSAGES.plannedPast),
  letter: z.string().trim().min(1, MY_PORTAL_MESSAGES.letterRequired).max(MY_PORTAL_FIELD_LIMITS.letter).refine((value) => value === '' || value.length >= MY_PORTAL_FIELD_LIMITS.letterMin, MY_PORTAL_MESSAGES.letterShort),
})

/** Signing the consent form: the box ticked and his full name typed exactly as `fullName`. */
export const consentSchema = (fullName: string) => z.object({
  agree: z.boolean().refine((value) => value, MY_PORTAL_MESSAGES.agreeRequired),
  typedName: z.string().trim().min(1, MY_PORTAL_MESSAGES.typedNameRequired).max(MY_PORTAL_FIELD_LIMITS.name)
    .refine((value) => value === '' || value.toLowerCase() === fullName.toLowerCase(), MY_PORTAL_MESSAGES.typedNameMismatch),
  signedOn: z.string().min(1, MY_PORTAL_MESSAGES.signedOnRequired),
})

/** Submitting the self-evaluation: every dimension rated and described, the goals reviewed (Save Draft keeps whatever is typed). */
export const selfEvaluationSchema = z.object({
  dimensions: z.array(z.object({
    name: z.string(),
    rating: z.string().min(1, MY_PORTAL_MESSAGES.ratingRequired),
    narrative: z.string().trim().min(1, MY_PORTAL_MESSAGES.narrativeRequired).max(MY_PORTAL_FIELD_LIMITS.narrative),
  })),
  goalsReview: z.string().trim().min(1, MY_PORTAL_MESSAGES.goalsRequired).max(MY_PORTAL_FIELD_LIMITS.goals),
})

export const signSchema = z.object({ response: z.string().trim().max(MY_PORTAL_FIELD_LIMITS.response) })

/** Refusing to sign needs a response. */
export const isRefusalValid = (response: string): boolean => response.trim() !== ''
