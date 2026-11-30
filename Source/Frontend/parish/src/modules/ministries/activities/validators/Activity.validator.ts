import { z } from 'zod'

/**
 * The column sizes of Parish.Activity (script 085) and the rules of the API validators (`ActivityLimits`, `ActivityBaseDTOValidator`); the API is
 * authoritative. The expenses (decimal(16,2): 14 digits and 2 decimals) are checked by the AMOUNT pattern, since that maximum is not exact in a JavaScript number.
 */
export const ACTIVITY_FIELD_LIMITS = Object.freeze({ title: 100, text: 2000, sponsor: 50, participantsDigits: 4, organizersMax: 50 } as const)

/** The statuses of the API (`ActivityStatus`, the legacy values); none is "Yet To Start". */
export const ACTIVITY_STATUSES = Object.freeze(['1', '2', '3', '4', '5', '6'] as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const ACTIVITY_MESSAGES = Object.freeze({
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 100 Characters Or Fewer.',
  startRequired: 'Date And Start Time Is Required.',
  statusInvalid: 'The Status Is Not Valid.',
  organizerRequired: 'Headed By Is Required.',
  organizersTooMany: 'At Most 50 Organizers Can Be Chosen.',
  scopeTooLong: 'Scope Or Objective Must Be 2000 Characters Or Fewer.',
  sponsorTooLong: 'Sponsored By Must Be 50 Characters Or Fewer.',
  participantsInvalid: 'Participants Must Be A Number From 0 To 9999.',
  expensesInvalid: 'Expenses Must Be An Amount From 0 With At Most 14 Digits And 2 Decimals.',
  resultsTooLong: 'Results Achieved Must Be 2000 Characters Or Fewer.',
  beforeEstablishment: 'The Activity Cannot Start Before The Establishment Date.',
} as const)

const WHOLE = /^\d{1,4}$/
const AMOUNT = /^\d{1,14}(\.\d{1,2})?$/
const STATUSES: readonly string[] = ACTIVITY_STATUSES

const text = (max: number, message: string) => z.string().trim().max(max, message)
const participants = z.string().trim().refine((value) => value === '' || WHOLE.test(value), ACTIVITY_MESSAGES.participantsInvalid)

/**
 * The schema of the activity form: a preview of the API validator with the same texts; `establishedOn` (`yyyy-MM-dd`, empty for the church) is the parent's
 * date the start cannot precede. The legacy "letters only" title filter is not copied. The server checks again, and also that the organisers belong to the
 * parent and that the title is free on the day.
 */
export const activitySchema = (establishedOn: string) =>
  z
    .object({
      title: text(ACTIVITY_FIELD_LIMITS.title, ACTIVITY_MESSAGES.titleTooLong).min(1, ACTIVITY_MESSAGES.titleRequired),
      startsAt: z.string().min(1, ACTIVITY_MESSAGES.startRequired),
      status: z.string().refine((value) => value === '' || STATUSES.includes(value), ACTIVITY_MESSAGES.statusInvalid),
      organizerIds: z.array(z.string()).min(1, ACTIVITY_MESSAGES.organizerRequired).max(ACTIVITY_FIELD_LIMITS.organizersMax, ACTIVITY_MESSAGES.organizersTooMany),
      scope: text(ACTIVITY_FIELD_LIMITS.text, ACTIVITY_MESSAGES.scopeTooLong),
      sponsoredBy: text(ACTIVITY_FIELD_LIMITS.sponsor, ACTIVITY_MESSAGES.sponsorTooLong),
      participantsMen: participants,
      participantsWomen: participants,
      participantsChildren: participants,
      expenses: z.string().trim().refine((value) => value === '' || AMOUNT.test(value), ACTIVITY_MESSAGES.expensesInvalid),
      results: text(ACTIVITY_FIELD_LIMITS.text, ACTIVITY_MESSAGES.resultsTooLong),
    })
    .superRefine((v, ctx) => {
      if (establishedOn !== '' && v.startsAt !== '' && v.startsAt.slice(0, establishedOn.length) < establishedOn) {
        ctx.addIssue({ code: 'custom', path: ['startsAt'], message: ACTIVITY_MESSAGES.beforeEstablishment })
      }
    })
