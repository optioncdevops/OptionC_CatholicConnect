import { z } from 'zod'
import { richTextLength } from '@app/utilities/richText'
import { shiftIsoDate } from '@app/utilities/dateFormat'
import { megabytesToBytes } from '@app/utilities/fileSize'
import type { EventFile } from '../types/Event.types'
import { dayOfMonthText, weekdayOfMonthText } from '../utils/eventRecurrence'

/** The column sizes of dbo.ChurchEvent and the rules of the ChurchEvent validators (DPCommon, Events contract section 1); the API is authoritative. */
export const EVENT_FIELD_LIMITS = Object.freeze({
  title: 200, scheduleNote: 200, venueName: 200, address: 500, url: 500, shortDescription: 500, description: 100000, descriptionText: 1000, costInfo: 500, contactName: 150,
  contactEmail: 256, maxLengthDays: 31, recurrenceMaxMonths: 12,
} as const)

/** The file rules of the API: the banner and the gallery JPEG or PNG of at most 5 MB (at most 20 gallery images), one flyer JPEG, PNG or PDF of at most 10 MB. */
export const EVENT_FILE_LIMITS = Object.freeze({
  image: { maxSizeMb: 5, extensions: ['jpg', 'jpeg', 'png'], maxCount: 20 },
  flyer: { maxSizeMb: 10, extensions: ['jpg', 'jpeg', 'png', 'pdf'], maxCount: 1 },
} as const)

/** The longest file name the API accepts (the `FileName` column, 255 characters). */
export const EVENT_FILE_NAME_MAX_LENGTH = 255

/** The statuses (`Status`): 1 Draft, 2 Published, 3 Archived. */
export const EVENT_STATUS = Object.freeze({ draft: '1', published: '2', archived: '3' } as const)

/** The recurrences (`Recurrence`): 0 None, 1 Weekly (the weekday of the start date), 2 Monthly (the day of the month of the start date), 3 Monthly (the weekday of the start date: every first Friday). */
export const EVENT_RECURRENCE = Object.freeze({ none: '0', weekly: '1', monthly: '2', monthlyWeekday: '3' } as const)

/** The kinds of an event file (`Kind`): 1 a gallery image, 2 the flyer. */
export const EVENT_FILE_KIND = Object.freeze({ image: 1, flyer: 2 } as const)

/** The statuses of the form and the Status filter. */
export const EVENT_STATUS_OPTIONS = Object.freeze([{ value: EVENT_STATUS.draft, label: 'Draft' }, { value: EVENT_STATUS.published, label: 'Published' }, { value: EVENT_STATUS.archived, label: 'Archived' }] as const)

/** The recurrences of the form; the two monthly ones say what the start date makes of them (`Monthly On Day 4`, `Monthly On The First Friday`). */
export const eventRecurrenceOptions = (startDate: string) => {
  const day = dayOfMonthText(startDate)
  const weekday = weekdayOfMonthText(startDate)
  return [
    { value: EVENT_RECURRENCE.none, label: 'None' },
    { value: EVENT_RECURRENCE.weekly, label: 'Weekly' },
    { value: EVENT_RECURRENCE.monthly, label: day === '' ? 'Monthly On The Same Date' : `Monthly On Day ${day}` },
    { value: EVENT_RECURRENCE.monthlyWeekday, label: weekday === '' ? 'Monthly On The Same Weekday' : `Monthly On The ${weekday}` },
  ]
}

/** The Source filter of the Parish portal (`@Source`: 0 all, 1 the parish's own, 2 the diocese's). */
export const EVENT_SOURCE_OPTIONS = Object.freeze([{ value: '0', label: 'All' }, { value: '1', label: 'Parish' }, { value: '2', label: 'Diocese' }] as const)

/** The When filter (`@When`: 1 upcoming, the default, 2 past, 0 all). */
export const EVENT_WHEN_OPTIONS = Object.freeze([{ value: '1', label: 'Upcoming' }, { value: '2', label: 'Past' }, { value: '0', label: 'All' }] as const)

/** The texts of the form and file rules, the same wording as the News texts of `DPCommonMessageCatalog` (the API is authoritative). */
export const EVENT_MESSAGES = Object.freeze({
  categoryRequired: 'Category Is Required.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 200 Characters Or Fewer.',
  startDateRequired: 'Start Date Is Required And Must Be A Valid Date.',
  endDateRequired: 'End Date Is Required And Must Be A Valid Date.',
  endDateBeforeStart: 'End Date Must Be On Or After Start Date.',
  eventTooLong: 'An Event Can Last At Most 31 Days.',
  timeFromInvalid: 'Time From Must Be A Valid Time.',
  timeToInvalid: 'Time To Must Be A Valid Time.',
  timeToBeforeFrom: 'Time To Must Be After Time From.',
  scheduleNoteTooLong: 'Schedule Note Must Be 200 Characters Or Fewer.',
  venueNameTooLong: 'Venue Name Must Be 200 Characters Or Fewer.',
  addressTooLong: 'Address Must Be 500 Characters Or Fewer.',
  mapUrlInvalid: 'Map URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.',
  onlineMeetingUrlInvalid: 'Online Meeting URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.',
  recurrenceInvalid: 'Recurrence Is Not Valid.',
  recurrenceUntilRequired: 'Repeat Until Is Required For A Repeating Event.',
  recurrenceUntilRange: 'Repeat Until Must Be After Start Date And At Most One Year After It.',
  shortDescriptionRequired: 'Short Description Is Required.',
  shortDescriptionTooLong: 'Short Description Must Be 500 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 100,000 Characters Or Fewer.',
  descriptionTextTooLong: 'Description Must Be 1,000 Characters Or Fewer.',
  registrationUrlInvalid: 'Registration URL Must Be A Valid Http Or Https Link Of At Most 500 Characters.',
  registrationDeadlineAfterStart: 'Registration Deadline Must Not Be After Start Date.',
  costInfoTooLong: 'Cost Must Be 500 Characters Or Fewer.',
  contactNameTooLong: 'Contact Name Must Be 150 Characters Or Fewer.',
  contactEmailInvalid: 'Contact Email Must Be A Valid Email Address Of At Most 256 Characters.',
  contactPhoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  statusRequired: 'Status Is Not Valid.',
  publishAtRequired: 'Publish Date Is Required.',
  expiresAtBeforePublish: 'Expires At Must Be After Publish At.',
  fileNameTooLong: 'File Name Must Be 255 Characters Or Fewer.',
  tooManyFiles: 'An Event Holds At Most 20 Gallery Images.',
  imageTooLarge: 'Image Must Be 5 MB Or Smaller.',
  imageInvalidType: 'Image Must Be A PNG Or JPEG Image.',
  flyerTooLarge: 'Flyer Must Be 10 MB Or Smaller.',
  flyerInvalidType: 'Flyer Must Be A PNG Or JPEG Image Or A PDF File.',
} as const)

/** An absolute http or https address (the API checks the same with `Uri`). */
const WEB_ADDRESS = /^https?:\/\/[^\s/$.?#].[^\s]*$/i

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const CONTACT_PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/** A `HH:mm` time (the API reads the same form). */
const TIME = /^([01]\d|2[0-3]):[0-5]\d$/

/** An optional web address: empty, or an absolute http or https address of at most 500 characters (one message for both, as the API). */
const webAddress = (invalid: string) =>
  z.string().trim().refine((value) => value === '' || (value.length <= EVENT_FIELD_LIMITS.url && WEB_ADDRESS.test(value)), invalid)

/** An optional time: empty, or `HH:mm`. */
const optionalTime = (invalid: string) => z.string().refine((value) => value === '' || TIME.test(value), invalid)

/**
 * The schema of the form: a preview of the API validators. The times count only when the event is not all-day, Repeat Until only when it repeats, the
 * registration link and deadline only when registration is required (the form hides them otherwise and the mapping sends null).
 */
export const eventSchema = z
  .object({
    categoryId: z.string().min(1, EVENT_MESSAGES.categoryRequired),
    title: z.string().trim().min(1, EVENT_MESSAGES.titleRequired).max(EVENT_FIELD_LIMITS.title, EVENT_MESSAGES.titleTooLong),
    startDate: z.string().min(1, EVENT_MESSAGES.startDateRequired),
    endDate: z.string().min(1, EVENT_MESSAGES.endDateRequired),
    isAllDay: z.boolean(),
    timeFrom: optionalTime(EVENT_MESSAGES.timeFromInvalid),
    timeTo: optionalTime(EVENT_MESSAGES.timeToInvalid),
    scheduleNote: z.string().trim().max(EVENT_FIELD_LIMITS.scheduleNote, EVENT_MESSAGES.scheduleNoteTooLong),
    venueName: z.string().trim().max(EVENT_FIELD_LIMITS.venueName, EVENT_MESSAGES.venueNameTooLong),
    address: z.string().trim().max(EVENT_FIELD_LIMITS.address, EVENT_MESSAGES.addressTooLong),
    mapUrl: webAddress(EVENT_MESSAGES.mapUrlInvalid),
    onlineMeetingUrl: webAddress(EVENT_MESSAGES.onlineMeetingUrlInvalid),
    recurrence: z.string().min(1, EVENT_MESSAGES.recurrenceInvalid),
    recurrenceUntil: z.string(),
    shortDescription: z.string().trim().min(1, EVENT_MESSAGES.shortDescriptionRequired).max(EVENT_FIELD_LIMITS.shortDescription, EVENT_MESSAGES.shortDescriptionTooLong),
    description: z.string().max(EVENT_FIELD_LIMITS.description, EVENT_MESSAGES.descriptionTooLong).refine((html) => richTextLength(html) <= EVENT_FIELD_LIMITS.descriptionText, EVENT_MESSAGES.descriptionTextTooLong),
    isRegistrationRequired: z.boolean(),
    registrationUrl: z.string().trim(),
    registrationDeadline: z.string(),
    costInfo: z.string().trim().max(EVENT_FIELD_LIMITS.costInfo, EVENT_MESSAGES.costInfoTooLong),
    contactName: z.string().trim().max(EVENT_FIELD_LIMITS.contactName, EVENT_MESSAGES.contactNameTooLong),
    contactEmail: z.string().trim().refine((value) => value === '' || (value.length <= EVENT_FIELD_LIMITS.contactEmail && z.email().safeParse(value).success), EVENT_MESSAGES.contactEmailInvalid),
    contactPhone: z.string().trim().refine((value) => value === '' || CONTACT_PHONE_PATTERN.test(value), EVENT_MESSAGES.contactPhoneInvalid),
    status: z.string().min(1, EVENT_MESSAGES.statusRequired),
    eventId: z.string(),
    publishAt: z.string(),
    expiresAt: z.string(),
    isFeatured: z.boolean(),
    roleIds: z.array(z.string()),
  })
  .superRefine((v, ctx) => {
    if (v.startDate !== '' && v.endDate !== '') {
      if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: EVENT_MESSAGES.endDateBeforeStart })
      else if (v.endDate > shiftIsoDate(v.startDate, 0, EVENT_FIELD_LIMITS.maxLengthDays)) ctx.addIssue({ code: 'custom', path: ['endDate'], message: EVENT_MESSAGES.eventTooLong })
    }
    if (!v.isAllDay && v.startDate !== '' && v.startDate === v.endDate && TIME.test(v.timeFrom) && TIME.test(v.timeTo) && v.timeTo <= v.timeFrom) {
      ctx.addIssue({ code: 'custom', path: ['timeTo'], message: EVENT_MESSAGES.timeToBeforeFrom })
    }
    if (v.recurrence !== EVENT_RECURRENCE.none) {
      if (v.recurrenceUntil === '') ctx.addIssue({ code: 'custom', path: ['recurrenceUntil'], message: EVENT_MESSAGES.recurrenceUntilRequired })
      else if (v.startDate !== '' && (v.recurrenceUntil <= v.startDate || v.recurrenceUntil > shiftIsoDate(v.startDate, EVENT_FIELD_LIMITS.recurrenceMaxMonths))) {
        ctx.addIssue({ code: 'custom', path: ['recurrenceUntil'], message: EVENT_MESSAGES.recurrenceUntilRange })
      }
    }
    if (v.isRegistrationRequired) {
      if (v.registrationUrl !== '' && (v.registrationUrl.length > EVENT_FIELD_LIMITS.url || !WEB_ADDRESS.test(v.registrationUrl))) {
        ctx.addIssue({ code: 'custom', path: ['registrationUrl'], message: EVENT_MESSAGES.registrationUrlInvalid })
      }
      if (v.registrationDeadline !== '' && v.startDate !== '' && v.registrationDeadline > v.startDate) {
        ctx.addIssue({ code: 'custom', path: ['registrationDeadline'], message: EVENT_MESSAGES.registrationDeadlineAfterStart })
      }
    }
    // A draft needs no Publish Date; a published or archived event does.
    if (v.status !== EVENT_STATUS.draft && v.publishAt === '') ctx.addIssue({ code: 'custom', path: ['publishAt'], message: EVENT_MESSAGES.publishAtRequired })
    if (v.publishAt !== '' && v.expiresAt !== '' && v.expiresAt <= v.publishAt) ctx.addIssue({ code: 'custom', path: ['expiresAt'], message: EVENT_MESSAGES.expiresAtBeforePublish })
  })

/** The outcome of `validateEventFiles`: the files that may be sent, and the first problem found (`undefined` when every chosen file was accepted). */
export interface EventFilesCheck {
  accepted: File[]
  message: string | undefined
}

/** The extension of a file name in lower case (`photo.JPG` gives `jpg`). */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/**
 * The files of a kind (`EVENT_FILE_KIND`) that may be added to an event that already holds `existing`: a gallery image JPEG or PNG of at most 5 MB and no more
 * than the room left of 20; the flyer one JPEG, PNG or PDF of at most 10 MB (a new flyer replaces the stored one, so there is always room for one). A file of the
 * wrong type or size is left out; past the room the rest is left out. The server checks the bytes and the count again.
 */
export const validateEventFiles = (existing: EventFile[], next: File[], kind: number): EventFilesCheck => {
  const isImage = kind === EVENT_FILE_KIND.image
  const rules = isImage ? EVENT_FILE_LIMITS.image : EVENT_FILE_LIMITS.flyer
  const room = isImage ? Math.max(rules.maxCount - existing.filter((file) => file.kind === kind).length, 0) : rules.maxCount
  const valid: File[] = []
  let message: string | undefined
  for (const file of next) {
    if (!(rules.extensions as readonly string[]).includes(extensionOf(file.name))) message ??= isImage ? EVENT_MESSAGES.imageInvalidType : EVENT_MESSAGES.flyerInvalidType
    else if (file.name.length > EVENT_FILE_NAME_MAX_LENGTH) message ??= EVENT_MESSAGES.fileNameTooLong
    else if (file.size > megabytesToBytes(rules.maxSizeMb)) message ??= isImage ? EVENT_MESSAGES.imageTooLarge : EVENT_MESSAGES.flyerTooLarge
    else valid.push(file)
  }
  if (isImage && valid.length > room) message ??= EVENT_MESSAGES.tooManyFiles
  return { accepted: valid.slice(0, room), message }
}

/** The When filter value of the past events: Convert To News is offered on the rows of that list only (the server checks the event again). */
export const EVENT_WHEN_PAST = '2'

/** The texts of the Convert To News dialog (the server's `NewsCategoryRequired` text). */
export const EVENT_CONVERT_MESSAGES = Object.freeze({ categoryRequired: 'Category Is Required.' } as const)

/** The Convert To News dialog: a news category is chosen; whether the event may be converted (published, finished, not converted yet) is decided by the server. */
export const eventConvertToNewsSchema = z.object({ categoryId: z.string().min(1, EVENT_CONVERT_MESSAGES.categoryRequired) })
