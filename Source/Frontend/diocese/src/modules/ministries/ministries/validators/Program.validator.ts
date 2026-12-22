import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { containsHtmlTag, isNameText } from '@app/utilities/textRules'

/*
 * Form rules of the Programs screens: a preview of the API validators (`ProgramBaseDTOValidator`, authoritative) with the same limits (`ProgramLimits` and the Diocese.Program
 * column sizes). Whether the name is already used in the diocese is decided by the server.
 */

/** Column sizes of Diocese.Program. */
export const PROGRAM_FIELD_LIMITS = Object.freeze({ name: 100, text: 500 } as const)

/** The status codes of a program and their words: 1 Pending, 2 In Progress, 3 Completed. */
export const PROGRAM_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Pending' },
  { value: '2', label: 'In Progress' },
  { value: '3', label: 'Completed' },
] as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const PROGRAM_MESSAGES = Object.freeze({
  nameRequired: 'Program Name Is Required.',
  nameTooLong: 'Program Name Is Too Long.',
  nameInvalid: 'Program Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  establishedRequired: 'Establishment Date Is Required.',
  establishedInFuture: 'Establishment Date Cannot Be In The Future.',
  statusRequired: 'Status Is Required.',
  visionTooLong: 'Vision Is Too Long.',
  visionHasHtml: 'Vision Must Not Contain HTML Tags.',
  missionTooLong: 'Mission Is Too Long.',
  missionHasHtml: 'Mission Must Not Contain HTML Tags.',
  descriptionTooLong: 'Description Is Too Long.',
  descriptionHasHtml: 'Description Must Not Contain HTML Tags.',
} as const)

const optionalText = (max: number, message: string, htmlMessage: string) => z.string().trim().max(max, message).refine((value) => !containsHtmlTag(value), htmlMessage)

/** The schema of the program form: the name (100), the establishment date (not in the future) and the status are required; vision, mission and description are up to 500 characters. */
export const programSchema = z.object({
  name: z.string().trim().min(1, PROGRAM_MESSAGES.nameRequired).max(PROGRAM_FIELD_LIMITS.name, PROGRAM_MESSAGES.nameTooLong).refine(isNameText, PROGRAM_MESSAGES.nameInvalid),
  establishedOn: z.string().min(1, PROGRAM_MESSAGES.establishedRequired).refine((value) => !isFutureIsoDate(value), PROGRAM_MESSAGES.establishedInFuture),
  status: z.string().refine((value) => PROGRAM_STATUS_OPTIONS.some((option) => option.value === value), PROGRAM_MESSAGES.statusRequired),
  vision: optionalText(PROGRAM_FIELD_LIMITS.text, PROGRAM_MESSAGES.visionTooLong, PROGRAM_MESSAGES.visionHasHtml),
  mission: optionalText(PROGRAM_FIELD_LIMITS.text, PROGRAM_MESSAGES.missionTooLong, PROGRAM_MESSAGES.missionHasHtml),
  description: optionalText(PROGRAM_FIELD_LIMITS.text, PROGRAM_MESSAGES.descriptionTooLong, PROGRAM_MESSAGES.descriptionHasHtml),
})
