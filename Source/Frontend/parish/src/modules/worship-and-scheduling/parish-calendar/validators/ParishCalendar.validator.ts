import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.CalendarItem (script 753) and the rules of the API validators (`ParishCalendarLimits`, `CalendarItemBaseDTOValidator`). */
export const CALENDAR_ITEM_LIMITS = Object.freeze({ title: 150, description: 2000, location: 150, coordinator: 100, audience: 100, spanDays: 31 } as const)

/** The recurrences of the API (`CalendarRecurrence`): once, daily, weekly, monthly, yearly. */
export const CALENDAR_RECURRENCES = Object.freeze(['0', '1', '2', '3', '4'] as const)

/** The reminders of the API, in minutes before the start (`ParishCalendarLimits.ReminderMinutes`). */
export const CALENDAR_REMINDERS = Object.freeze(['15', '60', '1440', '10080'] as const)

/** The statuses of the API (`CalendarItemStatus`, the activity statuses 1 to 6). */
export const CALENDAR_STATUSES = Object.freeze(['1', '2', '3', '4', '5', '6'] as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const CALENDAR_ITEM_MESSAGES = Object.freeze({
  categoryRequired: 'Category Is Required.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be At Most 150 Characters.',
  descriptionTooLong: 'Description Must Be At Most 2000 Characters.',
  locationTooLong: 'Location / Venue Must Be At Most 150 Characters.',
  coordinatorTooLong: 'Celebrant / Coordinator Must Be At Most 100 Characters.',
  audienceTooLong: 'Target Audience Must Be At Most 100 Characters.',
  startRequired: 'Start Date And Time Is Required.',
  endRequired: 'End Date And Time Is Required.',
  endBeforeStart: 'End Must Be After The Start.',
  spanTooLong: 'An Item Can Span At Most 31 Days.',
  recurringSameDay: 'A Recurring Item Must Start And End On The Same Day.',
  recurrenceInvalid: 'Choose A Valid Recurrence.',
  recursUntilInvalid: 'Repeat Until Must Not Be Before The Start Date.',
  reminderInvalid: 'Choose A Valid Reminder.',
  statusInvalid: 'Choose A Valid Status.',
} as const)

const RECURRENCES: readonly string[] = CALENDAR_RECURRENCES
const REMINDERS: readonly string[] = CALENDAR_REMINDERS
const STATUSES: readonly string[] = CALENDAR_STATUSES

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the calendar item form: a preview of the API validator with the same texts. An all-day item needs only its days; any other item also its
 * times. The server checks again, and also that the category is active and that no other item uses the location at the same time.
 */
export const calendarItemSchema = z
  .object({
    categoryId: z.string().min(1, CALENDAR_ITEM_MESSAGES.categoryRequired),
    title: text(CALENDAR_ITEM_LIMITS.title, CALENDAR_ITEM_MESSAGES.titleTooLong).min(1, CALENDAR_ITEM_MESSAGES.titleRequired),
    description: text(CALENDAR_ITEM_LIMITS.description, CALENDAR_ITEM_MESSAGES.descriptionTooLong),
    location: text(CALENDAR_ITEM_LIMITS.location, CALENDAR_ITEM_MESSAGES.locationTooLong),
    coordinator: text(CALENDAR_ITEM_LIMITS.coordinator, CALENDAR_ITEM_MESSAGES.coordinatorTooLong),
    targetAudience: text(CALENDAR_ITEM_LIMITS.audience, CALENDAR_ITEM_MESSAGES.audienceTooLong),
    isAllDay: z.boolean(),
    startDate: z.string().min(1, CALENDAR_ITEM_MESSAGES.startRequired),
    startTime: z.string(),
    endDate: z.string().min(1, CALENDAR_ITEM_MESSAGES.endRequired),
    endTime: z.string(),
    recurrence: z.string().refine((value) => RECURRENCES.includes(value), CALENDAR_ITEM_MESSAGES.recurrenceInvalid),
    recursUntil: z.string(),
    reminderMinutes: z.string().refine((value) => value === '' || REMINDERS.includes(value), CALENDAR_ITEM_MESSAGES.reminderInvalid),
    status: z.string().refine((value) => STATUSES.includes(value), CALENDAR_ITEM_MESSAGES.statusInvalid),
  })
  .superRefine((v, ctx) => {
    if (!v.isAllDay && v.startDate !== '' && v.startTime === '') ctx.addIssue({ code: 'custom', path: ['startTime'], message: CALENDAR_ITEM_MESSAGES.startRequired })
    if (!v.isAllDay && v.endDate !== '' && v.endTime === '') ctx.addIssue({ code: 'custom', path: ['endTime'], message: CALENDAR_ITEM_MESSAGES.endRequired })
    if (v.startDate === '' || v.endDate === '' || (!v.isAllDay && (v.startTime === '' || v.endTime === ''))) return
    const ordered = v.isAllDay ? v.endDate >= v.startDate : `${v.endDate}T${v.endTime}` > `${v.startDate}T${v.startTime}`
    if (!ordered) ctx.addIssue({ code: 'custom', path: [v.isAllDay ? 'endDate' : 'endTime'], message: CALENDAR_ITEM_MESSAGES.endBeforeStart })
    else if (v.endDate > shiftIsoDate(v.startDate, 0, CALENDAR_ITEM_LIMITS.spanDays)) ctx.addIssue({ code: 'custom', path: ['endDate'], message: CALENDAR_ITEM_MESSAGES.spanTooLong })
    else if (v.recurrence !== '0' && v.endDate !== v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: CALENDAR_ITEM_MESSAGES.recurringSameDay })
    if (v.recurrence !== '0' && v.recursUntil !== '' && v.recursUntil < v.startDate) {
      ctx.addIssue({ code: 'custom', path: ['recursUntil'], message: CALENDAR_ITEM_MESSAGES.recursUntilInvalid })
    }
  })
