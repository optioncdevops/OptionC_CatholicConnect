import { z } from 'zod'
import { containsHtmlTag } from '@app/utilities/textRules'

/*
 * Form rules of the activity screens (the Activities tab of a council, commission, association or community, and of a program): a preview of the API validators
 * (`ActivityBaseDTOValidator`, authoritative) with the same limits (`ActivityLimits` and the Diocese.Activity column sizes). Whether the title is already used on that day,
 * whether an organizer is an allowed person and whether the owner is active is decided by the server.
 */

/** Column sizes of Diocese.Activity, the participant and expense ranges, the organizer count of one save, and the rows of the organizer search. */
export const ACTIVITY_FIELD_LIMITS = Object.freeze({
  title: 100,
  text: 2000,
  sponsoredBy: 50,
  participantsMax: 9999,
  expensesMax: 9999999.99,
  maxOrganizers: 20,
  searchRows: 50,
} as const)

/** The status codes of an activity and their words, in the order of the legacy list: 1 Planned to 6 Cancelled. */
export const ACTIVITY_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Planned' },
  { value: '2', label: 'Pending' },
  { value: '3', label: 'In Progress' },
  { value: '4', label: 'Completed' },
  { value: '5', label: 'Postponed' },
  { value: '6', label: 'Cancelled' },
] as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const ACTIVITY_MESSAGES = Object.freeze({
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Is Too Long.',
  titleHasHtml: 'Title Must Not Contain HTML Tags.',
  startRequired: 'Date And Start Time Are Required.',
  startBeforeEstablished: 'Activity Cannot Start Before The Establishment Date.',
  statusRequired: 'Status Is Required.',
  objectiveTooLong: 'Objective Is Too Long.',
  objectiveHasHtml: 'Objective Must Not Contain HTML Tags.',
  resultsTooLong: 'Results Achieved Is Too Long.',
  resultsHasHtml: 'Results Achieved Must Not Contain HTML Tags.',
  sponsorTooLong: 'Sponsored By Is Too Long.',
  sponsorHasHtml: 'Sponsored By Must Not Contain HTML Tags.',
  participantsRequired: 'Number Of Participants Is Required.',
  participantsInvalid: 'Participants Must Be Between 0 And 9,999.',
  expensesRequired: 'Expenses Is Required.',
  expensesInvalid: 'Expenses Must Be Between 0 And 9,999,999.99.',
  organizersRequired: 'Headed By Is Required.',
  organizersTooMany: 'Too Many People Head This Activity.',
} as const)

const optionalText = (max: number, message: string, htmlMessage: string) => z.string().trim().max(max, message).refine((value) => !containsHtmlTag(value), htmlMessage)

const participants = () =>
  z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: ACTIVITY_MESSAGES.participantsRequired })
    else if (!Number.isInteger(value) || value < 0 || value > ACTIVITY_FIELD_LIMITS.participantsMax) ctx.addIssue({ code: 'custom', message: ACTIVITY_MESSAGES.participantsInvalid })
  })

/**
 * The schema of the activity form. `establishedOn` is the owner's establishment date (`''` while it is not known, or for a program): the activity cannot start before it.
 * The date and the time are required; the three participant counts and the expenses are required numbers in their ranges; at least one and at most 20 organizers.
 */
export const activitySchema = (establishedOn: string) =>
  z
    .object({
      title: z.string().trim().min(1, ACTIVITY_MESSAGES.titleRequired).max(ACTIVITY_FIELD_LIMITS.title, ACTIVITY_MESSAGES.titleTooLong).refine((value) => !containsHtmlTag(value), ACTIVITY_MESSAGES.titleHasHtml),
      startDate: z.string().min(1, ACTIVITY_MESSAGES.startRequired),
      startTime: z.string().min(1, ACTIVITY_MESSAGES.startRequired),
      status: z.string().refine((value) => ACTIVITY_STATUS_OPTIONS.some((option) => option.value === value), ACTIVITY_MESSAGES.statusRequired),
      objective: optionalText(ACTIVITY_FIELD_LIMITS.text, ACTIVITY_MESSAGES.objectiveTooLong, ACTIVITY_MESSAGES.objectiveHasHtml),
      sponsoredBy: optionalText(ACTIVITY_FIELD_LIMITS.sponsoredBy, ACTIVITY_MESSAGES.sponsorTooLong, ACTIVITY_MESSAGES.sponsorHasHtml),
      participantsMen: participants(),
      participantsWomen: participants(),
      participantsChildren: participants(),
      expenses: z.number().optional().superRefine((value, ctx) => {
        if (value === undefined) ctx.addIssue({ code: 'custom', message: ACTIVITY_MESSAGES.expensesRequired })
        else if (value < 0 || value > ACTIVITY_FIELD_LIMITS.expensesMax) ctx.addIssue({ code: 'custom', message: ACTIVITY_MESSAGES.expensesInvalid })
      }),
      resultsAchieved: optionalText(ACTIVITY_FIELD_LIMITS.text, ACTIVITY_MESSAGES.resultsTooLong, ACTIVITY_MESSAGES.resultsHasHtml),
      organizerIds: z.array(z.string()).min(1, ACTIVITY_MESSAGES.organizersRequired).max(ACTIVITY_FIELD_LIMITS.maxOrganizers, ACTIVITY_MESSAGES.organizersTooMany),
    })
    .superRefine((values, ctx) => {
      if (values.startDate !== '' && establishedOn !== '' && values.startDate < establishedOn) {
        ctx.addIssue({ code: 'custom', path: ['startDate'], message: ACTIVITY_MESSAGES.startBeforeEstablished })
      }
    })
