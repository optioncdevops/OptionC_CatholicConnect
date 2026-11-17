import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes and ranges of dbo.Event and Event.EventDetail and the rules of the API validators; the API is authoritative. */
export const EVENT_FIELD_LIMITS = Object.freeze({
  name: 50,
  description: 500,
  tags: 200,
  greeting: 200,
  participantsMin: 1,
  participantsMax: 99999,
  volunteersMin: 0,
  volunteersMax: 999,
} as const)

/** The image rules of the API (`EventFile`): PNG or JPEG, a cover image at most 2 MB, a logo at most 1 MB, at most 10 images per event, a declared name at most 100 characters. */
export const EVENT_FILE_LIMITS = Object.freeze({
  imageMaxSizeMb: 2,
  logoMaxSizeMb: 1,
  maxImages: 10,
  maxFileNameLength: 100,
  extensions: ['png', 'jpg', 'jpeg'],
} as const)

/** The texts of the form rules (the same as the API validators where the API has one). */
export const EVENT_MESSAGES = Object.freeze({
  nameRequired: 'Event Name Is Required.',
  nameTooLong: 'Event Name Must Be 50 Characters Or Fewer.',
  nameInvalid: 'Event Name Cannot Contain The Characters < Or >.',
  descriptionRequired: 'Description Is Required.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
  participantsRequired: 'Number Of Participants Is Required.',
  participantsRange: 'Number Of Participants Must Be A Whole Number From 1 To 99999.',
  tagsTooLong: 'Tags Must Be 200 Characters Or Fewer.',
  startDateRequired: 'Start Date Is Required.',
  startTimeRequired: 'Start Time Is Required.',
  endDateRequired: 'End Date Is Required.',
  endTimeRequired: 'End Time Is Required.',
  dateInvalid: 'Enter A Valid Date.',
  timeInvalid: 'Enter A Valid Time.',
  endBeforeStart: 'End Date Cannot Be Before The Start Date.',
  endTimeBeforeStart: 'End Time Must Be After The Start Time.',
  timeZoneRequired: 'Time Zone Is Required.',
  locationRequired: 'Location Is Required.',
  categoryRequired: 'Category Is Required.',
  statusRequired: 'Status Is Required.',
  coordinatorRequired: 'Coordinator Is Required.',
  targetAmountEmpty: 'Target Amount Is Required.',
  targetAmountRequired: 'Target Amount Must Be Greater Than 0 For A Fund Raising Event.',
  volunteersEmpty: 'Max Volunteers Is Required.',
  volunteersRange: 'Max Volunteers Must Be A Whole Number From 0 To 999.',
  greetingTooLong: 'A Greeting Must Be 200 Characters Or Fewer.',
  imageType: 'An Event Image Must Be A PNG Or JPEG Image.',
  imageSize: 'An Event Image Must Be 2 MB Or Smaller.',
  logoSize: 'The Organizer Logo Must Be 1 MB Or Smaller.',
  fileNameTooLong: 'A File Name Must Be 100 Characters Or Fewer.',
  imageCount: 'An Event Can Have At Most 10 Images.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const TIME_PATTERN = /^\d{2}:\d{2}(:\d{2})?$/
const TIME_LENGTH = 5

/** A required whole number in a range, held as `number | undefined` while the field is empty. */
const wholeNumber = (min: number, max: number, requiredMessage: string, rangeMessage: string) =>
  z.number().optional().superRefine((value, ctx) => {
    if (value === undefined) ctx.addIssue({ code: 'custom', message: requiredMessage })
    else if (!Number.isInteger(value) || value < min || value > max) ctx.addIssue({ code: 'custom', message: rangeMessage })
  })

/** A required date or time field: filled, then in the right format. */
const dateField = (requiredMessage: string) => z.string().min(1, requiredMessage).regex(DATE_PATTERN, EVENT_MESSAGES.dateInvalid)
const timeField = (requiredMessage: string) => z.string().min(1, requiredMessage).regex(TIME_PATTERN, EVENT_MESSAGES.timeInvalid)

/**
 * Form rules of the event form: a preview of the API validator that shows the same texts. The server stays authoritative: it also refuses a
 * duplicate name, a start in the past (on its own clock and the event's time zone), a lookup of another parish and a locked (Completed) event.
 */
export const eventSchema = z
  .object({
    name: z
      .string()
      .trim()
      .min(1, EVENT_MESSAGES.nameRequired)
      .max(EVENT_FIELD_LIMITS.name, EVENT_MESSAGES.nameTooLong)
      .refine((value) => !/[<>]/.test(value), EVENT_MESSAGES.nameInvalid),
    description: z.string().trim().min(1, EVENT_MESSAGES.descriptionRequired).max(EVENT_FIELD_LIMITS.description, EVENT_MESSAGES.descriptionTooLong),
    modeOfEvent: z.string(),
    numberOfParticipants: wholeNumber(EVENT_FIELD_LIMITS.participantsMin, EVENT_FIELD_LIMITS.participantsMax, EVENT_MESSAGES.participantsRequired, EVENT_MESSAGES.participantsRange),
    tags: z.string().trim().max(EVENT_FIELD_LIMITS.tags, EVENT_MESSAGES.tagsTooLong),
    startDate: dateField(EVENT_MESSAGES.startDateRequired),
    startTime: timeField(EVENT_MESSAGES.startTimeRequired),
    endDate: dateField(EVENT_MESSAGES.endDateRequired),
    endTime: timeField(EVENT_MESSAGES.endTimeRequired),
    timeZoneId: z.string().min(1, EVENT_MESSAGES.timeZoneRequired),
    isFundRaising: z.boolean(),
    targetAmount: z.number().optional(),
    isVolunteerRequired: z.boolean(),
    maxVolunteers: z.number().optional(),
    isGlobalShare: z.boolean(),
    locationId: z.string().min(1, EVENT_MESSAGES.locationRequired),
    categoryId: z.string().min(1, EVENT_MESSAGES.categoryRequired),
    eventTypeId: z.string().nullable(),
    statusId: z.string().min(1, EVENT_MESSAGES.statusRequired),
    coordinatorUserId: z.string().min(1, EVENT_MESSAGES.coordinatorRequired),
  })
  .superRefine((v, ctx) => {
    if (DATE_PATTERN.test(v.startDate) && DATE_PATTERN.test(v.endDate)) {
      if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: EVENT_MESSAGES.endBeforeStart })
      else if (v.endDate === v.startDate && TIME_PATTERN.test(v.startTime) && TIME_PATTERN.test(v.endTime) && v.endTime.slice(0, TIME_LENGTH) <= v.startTime.slice(0, TIME_LENGTH)) {
        ctx.addIssue({ code: 'custom', path: ['endTime'], message: EVENT_MESSAGES.endTimeBeforeStart })
      }
    }
    if (v.isFundRaising) {
      if (v.targetAmount === undefined) ctx.addIssue({ code: 'custom', path: ['targetAmount'], message: EVENT_MESSAGES.targetAmountEmpty })
      else if (v.targetAmount <= 0) ctx.addIssue({ code: 'custom', path: ['targetAmount'], message: EVENT_MESSAGES.targetAmountRequired })
    }
    if (v.isVolunteerRequired) {
      const volunteers = v.maxVolunteers
      if (volunteers === undefined) {
        ctx.addIssue({ code: 'custom', path: ['maxVolunteers'], message: EVENT_MESSAGES.volunteersEmpty })
      } else if (!Number.isInteger(volunteers) || volunteers < EVENT_FIELD_LIMITS.volunteersMin || volunteers > EVENT_FIELD_LIMITS.volunteersMax) {
        ctx.addIssue({ code: 'custom', path: ['maxVolunteers'], message: EVENT_MESSAGES.volunteersRange })
      }
    }
  })

/** Form rules of the greetings card: two optional texts of at most 200 characters. */
export const eventGreetingsSchema = z.object({
  greeting1: z.string().trim().max(EVENT_FIELD_LIMITS.greeting, EVENT_MESSAGES.greetingTooLong),
  greeting2: z.string().trim().max(EVENT_FIELD_LIMITS.greeting, EVENT_MESSAGES.greetingTooLong),
})

/** The extension of a file name in lower case, without the dot (`''` when there is none). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem with an event image or a logo file (type, size, name length), or `undefined` when it is acceptable. The upload control and the card use the same limits. */
const validateFile = (file: File, maxSizeMb: number, sizeMessage: string): string | undefined => {
  const allowed: readonly string[] = EVENT_FILE_LIMITS.extensions
  if (!allowed.includes(extensionOf(file.name))) return EVENT_MESSAGES.imageType
  if (file.size > megabytesToBytes(maxSizeMb)) return sizeMessage
  if (file.name.length > EVENT_FILE_LIMITS.maxFileNameLength) return EVENT_MESSAGES.fileNameTooLong
  return undefined
}

/** The problem with a cover image file, or `undefined`. */
export const validateEventImage = (file: File): string | undefined => validateFile(file, EVENT_FILE_LIMITS.imageMaxSizeMb, EVENT_MESSAGES.imageSize)

/** The problem with an organizer logo file, or `undefined`. */
export const validateEventLogo = (file: File): string | undefined => validateFile(file, EVENT_FILE_LIMITS.logoMaxSizeMb, EVENT_MESSAGES.logoSize)

/** The problem with a batch of cover images to add to an event that already holds `stored` of them, or `undefined`: at most 10 in all, each one valid. */
export const validateEventImageBatch = (files: readonly File[], stored: number): string | undefined => {
  if (stored + files.length > EVENT_FILE_LIMITS.maxImages) return EVENT_MESSAGES.imageCount
  for (const file of files) {
    const problem = validateEventImage(file)
    if (problem) return problem
  }
  return undefined
}
