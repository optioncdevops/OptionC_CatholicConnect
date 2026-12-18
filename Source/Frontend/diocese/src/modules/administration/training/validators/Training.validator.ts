import { z } from 'zod'
import { isoDatePart } from '@app/utilities/dateFormat'
import { richTextToPlain } from '@app/utilities/richText'
import { toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { TrainingSessionFormRow } from '../types/Training.types'

/*
 * Form rules of the Training screens: a preview. The legacy `Training/SaveEvent` validates nothing itself (Inventory E, section 13: an
 * empty or non-numeric credit hours value or a capacity over 32,767 ends in a 500), so these rules keep such values from being sent.
 * The legacy procedures and the Diocese API forwarder stay authoritative.
 */

/**
 * Limits of a training event: the column sizes of the legacy procedures (title, instructor and location varchar(100), city varchar(50)),
 * the legacy page's limits where the column has none (description 250 characters of text, capacity 4 digits, credit hours 5 characters),
 * and the 1,000 characters of the legacy `@UsersList` of one registration call, and the one session an event needs at least.
 */
export const TRAINING_FIELD_LIMITS = Object.freeze({
  title: 100,
  description: 250,
  capacity: 4,
  city: 50,
  instructor: 100,
  location: 100,
  creditHours: 5,
  usersListCharacters: 1000,
  minSessions: 1,
} as const)

/** The texts of the form rules: Title Case sentences that name the field. */
export const TRAINING_MESSAGES = Object.freeze({
  titleRequired: 'Event Name Is Required.',
  titleTooLong: 'Event Name Must Be At Most 100 Characters.',
  registrationStartRequired: 'Registration Starts Is Required.',
  registrationStartInPast: 'Registration Starts Must Be Today Or Later.',
  registrationEndRequired: 'Registration Ends Is Required.',
  registrationEndBeforeStart: 'Registration Ends Cannot Be Before Registration Starts.',
  descriptionRequired: 'Content Is Required.',
  descriptionTooLong: 'Content Must Be At Most 250 Characters.',
  categoryRequired: 'Category Is Required.',
  subCategoryRequired: 'Sub Category Is Required.',
  timeOfDayRequired: 'Time Type Is Required.',
  capacityRequired: 'Capacity Is Required.',
  capacityInvalid: 'Capacity Must Be A Whole Number Greater Than Zero.',
  capacityBelowRegistrations: 'Capacity Cannot Be Less Than The Current Registrations.',
  registrationsOverCapacity: 'Registrations Cannot Exceed The Capacity Of The Event.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be At Most 50 Characters.',
  stateRequired: 'State Is Required.',
  stateInvalid: 'Select A State From The List.',
  sessionsRequired: 'Add At Least One Session.',
  sessionStartRequired: 'Start Time Is Required.',
  sessionStartBeforeRegistration: 'Start Time Must Be On Or After Registration Starts.',
  sessionEndRequired: 'End Time Is Required.',
  sessionEndBeforeStart: 'End Time Must Be After Start Time.',
  sessionsOverlap: 'Sessions Must Not Overlap.',
  creditHoursRequired: 'Credit Hours Is Required.',
  creditHoursInvalid: 'Credit Hours Must Be A Number Greater Than Zero With At Most Two Decimals And Five Characters.',
  instructorRequired: 'Instructor Is Required.',
  instructorTooLong: 'Instructor Must Be At Most 100 Characters.',
  locationRequired: 'Location Is Required.',
  locationTooLong: 'Location Must Be At Most 100 Characters.',
  staffRequired: 'Select At Least One Staff Member.',
  staffTooMany: 'Too Many Staff Members Were Selected: Add Them In Smaller Groups.',
  schoolRequired: 'Select A School First.',
  certificationRangeInvalid: 'The Start Year Cannot Be After The End Year.',
} as const)

/** The Time Period filter of the event list (legacy `monthsBack`: `-1` every event, else the months back). */
export const TRAINING_PERIOD_OPTIONS = Object.freeze([
  { value: '-1', label: 'All Events' },
  { value: '1', label: '1 Month Back' },
  { value: '2', label: '2 Months Back' },
  { value: '3', label: '3 Months Back' },
  { value: '4', label: '4 Months Back' },
  { value: '5', label: '5 Months Back' },
  { value: '6', label: '6 Months Back' },
] as const)

/** The value of "All Events" (the default of the Time Period filter). */
export const ALL_TRAINING_EVENTS = '-1'

/** The states the legacy save looks up by code (`StateList.StateAbbr`; the legacy page's list: the 50 states, Puerto Rico and the Virgin Islands). */
export const TRAINING_STATES = Object.freeze([
  { value: 'AL', label: 'Alabama' }, { value: 'AK', label: 'Alaska' }, { value: 'AZ', label: 'Arizona' }, { value: 'AR', label: 'Arkansas' },
  { value: 'CA', label: 'California' }, { value: 'CO', label: 'Colorado' }, { value: 'CT', label: 'Connecticut' }, { value: 'DE', label: 'Delaware' },
  { value: 'FL', label: 'Florida' }, { value: 'GA', label: 'Georgia' }, { value: 'HI', label: 'Hawaii' }, { value: 'ID', label: 'Idaho' },
  { value: 'IL', label: 'Illinois' }, { value: 'IN', label: 'Indiana' }, { value: 'IA', label: 'Iowa' }, { value: 'KS', label: 'Kansas' },
  { value: 'KY', label: 'Kentucky' }, { value: 'LA', label: 'Louisiana' }, { value: 'ME', label: 'Maine' }, { value: 'MD', label: 'Maryland' },
  { value: 'MA', label: 'Massachusetts' }, { value: 'MI', label: 'Michigan' }, { value: 'MN', label: 'Minnesota' }, { value: 'MS', label: 'Mississippi' },
  { value: 'MO', label: 'Missouri' }, { value: 'MT', label: 'Montana' }, { value: 'NE', label: 'Nebraska' }, { value: 'NV', label: 'Nevada' },
  { value: 'NH', label: 'New Hampshire' }, { value: 'NJ', label: 'New Jersey' }, { value: 'NM', label: 'New Mexico' }, { value: 'NY', label: 'New York' },
  { value: 'NC', label: 'North Carolina' }, { value: 'ND', label: 'North Dakota' }, { value: 'OH', label: 'Ohio' }, { value: 'OK', label: 'Oklahoma' },
  { value: 'OR', label: 'Oregon' }, { value: 'PA', label: 'Pennsylvania' }, { value: 'RI', label: 'Rhode Island' }, { value: 'SC', label: 'South Carolina' },
  { value: 'SD', label: 'South Dakota' }, { value: 'TN', label: 'Tennessee' }, { value: 'TX', label: 'Texas' }, { value: 'UT', label: 'Utah' },
  { value: 'VT', label: 'Vermont' }, { value: 'VA', label: 'Virginia' }, { value: 'WA', label: 'Washington' }, { value: 'WV', label: 'West Virginia' },
  { value: 'WI', label: 'Wisconsin' }, { value: 'WY', label: 'Wyoming' }, { value: 'PR', label: 'Puerto Rico' }, { value: 'VI', label: 'Virgin Islands' },
] as const)

/** Credit hours as the legacy `decimal(7,2)` reads them: digits with at most two decimals. */
const CREDIT_HOURS = /^\d+(\.\d{1,2})?$/

/** Whole digits only (the capacity). */
const DIGITS = /^\d+$/

/** The `yyyy-MM-dd` part of a `yyyy-MM-ddTHH:mm` time of a session. */
const sessionDate = (value: string): string => isoDatePart(value)

/** Whether two sessions (`yyyy-MM-ddTHH:mm` times, which compare as text) overlap; a session may start when the other ends. */
const sessionsOverlap = (a: TrainingSessionFormRow, b: TrainingSessionFormRow): boolean =>
  a.startDateTime !== '' && a.endDateTime !== '' && b.startDateTime !== '' && b.endDateTime !== '' && a.startDateTime < b.endDateTime && b.startDateTime < a.endDateTime

/**
 * The rules of one session (the Diocese API checks the same): start and end required, the end after the start, the start not before the
 * registration start (`registrationStart`, `''` when not chosen yet), no overlap with the event's other sessions (`otherSessions`), credit hours
 * a number above zero with at most two decimals and five characters, instructor and location required.
 */
const sessionRules = (registrationStart: string, otherSessions: readonly TrainingSessionFormRow[] = []) =>
  z
    .object({
      sessionId: z.number(),
      startDateTime: z.string().min(1, TRAINING_MESSAGES.sessionStartRequired),
      endDateTime: z.string().min(1, TRAINING_MESSAGES.sessionEndRequired),
      creditHours: z
        .string()
        .trim()
        .min(1, TRAINING_MESSAGES.creditHoursRequired)
        .max(TRAINING_FIELD_LIMITS.creditHours, TRAINING_MESSAGES.creditHoursInvalid)
        .refine((value) => CREDIT_HOURS.test(value) && (toNumberOrUndefined(value) ?? 0) > 0, TRAINING_MESSAGES.creditHoursInvalid),
      instructor: z.string().trim().min(1, TRAINING_MESSAGES.instructorRequired).max(TRAINING_FIELD_LIMITS.instructor, TRAINING_MESSAGES.instructorTooLong),
      location: z.string().trim().min(1, TRAINING_MESSAGES.locationRequired).max(TRAINING_FIELD_LIMITS.location, TRAINING_MESSAGES.locationTooLong),
    })
    .superRefine((session, context) => {
      if (session.startDateTime !== '' && registrationStart !== '' && sessionDate(session.startDateTime) < registrationStart) {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.sessionStartBeforeRegistration, path: ['startDateTime'] })
      }
      if (session.startDateTime !== '' && session.endDateTime !== '' && session.endDateTime <= session.startDateTime) {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.sessionEndBeforeStart, path: ['endDateTime'] })
      }
      if (otherSessions.some((other) => sessionsOverlap(session, other))) {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.sessionsOverlap, path: ['startDateTime'] })
      }
    })

/** The schema of the session dialog, with the registration start the event form holds at the moment and the event's other sessions. */
export const trainingSessionSchema = (registrationStart: string, otherSessions: readonly TrainingSessionFormRow[] = []) => sessionRules(registrationStart, otherSessions)

/**
 * The schema of the event form. The capacity is not below the event's current registrations (`registrationCount`, 0 for an add). An add must open registration today or later (the legacy page asked it on edit too, which made an old
 * event impossible to save). A sub category is required only when the chosen category has some (`hasSubCategories`): the legacy page
 * could not save a category without sub categories. Each session follows the session rules against the registration start.
 */
export const trainingEventSchema = (isNew: boolean, today: string, hasSubCategories: boolean, registrationCount = 0) =>
  z
    .object({
      title: z.string().trim().min(1, TRAINING_MESSAGES.titleRequired).max(TRAINING_FIELD_LIMITS.title, TRAINING_MESSAGES.titleTooLong),
      registrationStartDate: z.string().min(1, TRAINING_MESSAGES.registrationStartRequired),
      registrationEndDate: z.string().min(1, TRAINING_MESSAGES.registrationEndRequired),
      description: z
        .string()
        .refine((html) => richTextToPlain(html) !== '', TRAINING_MESSAGES.descriptionRequired)
        .refine((html) => richTextToPlain(html).length <= TRAINING_FIELD_LIMITS.description, TRAINING_MESSAGES.descriptionTooLong),
      categoryId: z.string().min(1, TRAINING_MESSAGES.categoryRequired),
      subCategoryId: z.string(),
      timeOfDayId: z.string().min(1, TRAINING_MESSAGES.timeOfDayRequired),
      capacity: z
        .string()
        .trim()
        .min(1, TRAINING_MESSAGES.capacityRequired)
        .refine((value) => DIGITS.test(value) && value.length <= TRAINING_FIELD_LIMITS.capacity && toPositiveInt(value) !== undefined, TRAINING_MESSAGES.capacityInvalid),
      city: z.string().trim().min(1, TRAINING_MESSAGES.cityRequired).max(TRAINING_FIELD_LIMITS.city, TRAINING_MESSAGES.cityTooLong),
      state: z
        .string()
        .min(1, TRAINING_MESSAGES.stateRequired)
        .refine((value) => TRAINING_STATES.some((state) => state.value === value), TRAINING_MESSAGES.stateInvalid),
      sessions: z.array(z.custom<TrainingSessionFormRow>()).min(TRAINING_FIELD_LIMITS.minSessions, TRAINING_MESSAGES.sessionsRequired),
    })
    .superRefine((values, context) => {
      if (isNew && values.registrationStartDate !== '' && values.registrationStartDate < today) {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.registrationStartInPast, path: ['registrationStartDate'] })
      }
      if (values.registrationStartDate !== '' && values.registrationEndDate !== '' && values.registrationEndDate < values.registrationStartDate) {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.registrationEndBeforeStart, path: ['registrationEndDate'] })
      }
      const capacity = toPositiveInt(values.capacity.trim())
      if (capacity !== undefined && capacity < registrationCount) {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.capacityBelowRegistrations, path: ['capacity'] })
      }
      if (hasSubCategories && values.subCategoryId === '') {
        context.addIssue({ code: 'custom', message: TRAINING_MESSAGES.subCategoryRequired, path: ['subCategoryId'] })
      }
      values.sessions.forEach((session, index) => {
        const result = sessionRules(values.registrationStartDate, values.sessions.filter((_, other) => other !== index)).safeParse(session)
        if (!result.success) for (const issue of result.error.issues) context.addIssue({ code: 'custom', message: issue.message, path: ['sessions', index, ...issue.path.map(String)] })
      })
    })

/** The message that refuses a staff registration (nothing chosen, or more ids than the legacy 1,000-character list holds), or `undefined`. */
export const validateStaffSelection = (userIds: readonly string[]): string | undefined => {
  if (userIds.length === 0) return TRAINING_MESSAGES.staffRequired
  return userIds.join(',').length > TRAINING_FIELD_LIMITS.usersListCharacters ? TRAINING_MESSAGES.staffTooMany : undefined
}

/** The message that refuses registrations beyond the event's capacity (`capacity` undefined when unknown: not checked), or `undefined`. */
export const validateCapacity = (capacity: number | undefined, registered: number, adding: number): string | undefined =>
  capacity !== undefined && registered + adding > capacity ? TRAINING_MESSAGES.registrationsOverCapacity : undefined

/** The message that refuses a whole-school action without a school, or `undefined`. */
export const validateSchoolChoice = (schoolId: number | undefined): string | undefined => (schoolId === undefined ? TRAINING_MESSAGES.schoolRequired : undefined)

/** The message that refuses a certification range whose start year is after its end year, or `undefined`. */
export const validateCertificationRange = (startYear: string, endYear: string): string | undefined => {
  const start = toPositiveInt(startYear)
  const end = toPositiveInt(endYear)
  return start === undefined || end === undefined || start > end ? TRAINING_MESSAGES.certificationRangeInvalid : undefined
}
