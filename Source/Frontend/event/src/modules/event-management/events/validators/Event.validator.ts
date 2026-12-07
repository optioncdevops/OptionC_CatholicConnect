import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { EVENT_MODES } from '../utils/eventUtils'

/** The column sizes and ranges of dbo.Event and Event.EventDetail and the rules of the API validators; the API is authoritative. */
export const EVENT_FIELD_LIMITS = Object.freeze({
  name: 50,
  description: 500,
  greeting: 200,
  participantsMin: 1,
  participantsMax: 99999,
  contactsMax: 50,
  meetingLink: 500,
} as const)

/** The image rules of the API (`EventFile`): PNG, JPEG or GIF, a cover image at most 2 MB, a logo at most 1 MB, at most 10 images per event, a declared name at most 100 characters. */
export const EVENT_FILE_LIMITS = Object.freeze({
  imageMaxSizeMb: 2,
  logoMaxSizeMb: 1,
  maxImages: 10,
  maxFileNameLength: 100,
  extensions: ['png', 'jpg', 'jpeg', 'gif'],
} as const)

/** The texts of the form rules (the same as the API validators where the API has one). */
export const EVENT_MESSAGES = Object.freeze({
  nameRequired: 'Event name is required.',
  contactsTooMany: 'Choose at most 50 contacts.',
  nameTooLong: 'Event name must be 50 characters or fewer.',
  nameInvalid: 'Event Name Cannot Contain The Characters < Or >.',
  descriptionRequired: 'Description is required.',
  descriptionTooLong: 'Description must be 500 characters or fewer.',
  participantsRequired: 'Number of participants is required.',
  participantsRange: 'Number of participants must be a whole number from 1 to 99999.',
  startDateRequired: 'Start date is required.',
  startTimeRequired: 'Start time is required.',
  endDateRequired: 'End date is required.',
  endTimeRequired: 'End time is required.',
  dateInvalid: 'Enter a valid date.',
  timeInvalid: 'Enter a valid time.',
  endBeforeStart: 'End date cannot be before the start date.',
  endTimeBeforeStart: 'End time must be after the start time.',
  timeZoneRequired: 'Time zone is required.',
  currencyRequired: 'Currency is required.',
  locationRequired: 'Location is required.',
  meetingLinkRequired: 'Meeting link is required for an online event.',
  meetingLinkInvalid: 'Meeting link must be a valid HTTP or HTTPS address.',
  meetingLinkTooLong: 'Meeting link must be at most 500 characters.',
  categoryRequired: 'Category is required.',
  coordinatorRequired: 'Coordinator is required.',
  targetAmountEmpty: 'Target amount is required.',
  targetAmountRequired: 'Target amount must be greater than 0 for a fundraising event.',
  greetingTooLong: 'A greeting must be 200 characters or fewer.',
  imageType: 'An event image must be a PNG, JPEG or GIF image.',
  imageSize: 'An event image must be 2 MB or smaller.',
  logoSize: 'The event logo must be 1 MB or smaller.',
  fileNameTooLong: 'A file name must be 100 characters or fewer.',
  imageCount: 'An event can have at most 10 images.',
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

/** True when the text is an absolute http or https address with a host (the API rule of the meeting link). */
const isHttpAddress = (text: string): boolean => {
  try {
    const url = new URL(text)
    return (url.protocol === 'http:' || url.protocol === 'https:') && url.hostname !== ''
  } catch {
    return false
  }
}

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
    startDate: dateField(EVENT_MESSAGES.startDateRequired),
    startTime: timeField(EVENT_MESSAGES.startTimeRequired),
    endDate: dateField(EVENT_MESSAGES.endDateRequired),
    endTime: timeField(EVENT_MESSAGES.endTimeRequired),
    timeZoneId: z.string().min(1, EVENT_MESSAGES.timeZoneRequired),
    currencyCode: z.string().min(1, EVENT_MESSAGES.currencyRequired),
    isFundRaising: z.boolean(),
    targetAmount: z.number().optional(),
    isGlobalShare: z.boolean(),
    locationId: z.string(),
    meetingLink: z.string().trim().max(EVENT_FIELD_LIMITS.meetingLink, EVENT_MESSAGES.meetingLinkTooLong),
    categoryId: z.string().min(1, EVENT_MESSAGES.categoryRequired),
    eventTypeId: z.string().nullable(),
    statusId: z.string(),
    coordinatorUserId: z.string().min(1, EVENT_MESSAGES.coordinatorRequired),
    checklistEnabled: z.boolean(),
    budgetEnabled: z.boolean(),
    donationEnabled: z.boolean(),
    inKindGiftsEnabled: z.boolean(),
    registrationFormEnabled: z.boolean(),
    discountsEnabled: z.boolean(),
    sponsorsEnabled: z.boolean(),
    speakersEnabled: z.boolean(),
    photoGalleryEnabled: z.boolean(),
    contactIds: z.array(z.string()).max(EVENT_FIELD_LIMITS.contactsMax, EVENT_MESSAGES.contactsTooMany),
    greeting1: z.string().trim().max(EVENT_FIELD_LIMITS.greeting, EVENT_MESSAGES.greetingTooLong),
    greeting2: z.string().trim().max(EVENT_FIELD_LIMITS.greeting, EVENT_MESSAGES.greetingTooLong),
  })
  .superRefine((v, ctx) => {
    if (v.modeOfEvent === EVENT_MODES.online) {
      if (v.meetingLink === '') ctx.addIssue({ code: 'custom', path: ['meetingLink'], message: EVENT_MESSAGES.meetingLinkRequired })
      else if (!isHttpAddress(v.meetingLink)) ctx.addIssue({ code: 'custom', path: ['meetingLink'], message: EVENT_MESSAGES.meetingLinkInvalid })
    } else {
      if (v.locationId === '') ctx.addIssue({ code: 'custom', path: ['locationId'], message: EVENT_MESSAGES.locationRequired })
      if (v.meetingLink !== '' && !isHttpAddress(v.meetingLink)) ctx.addIssue({ code: 'custom', path: ['meetingLink'], message: EVENT_MESSAGES.meetingLinkInvalid })
    }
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
