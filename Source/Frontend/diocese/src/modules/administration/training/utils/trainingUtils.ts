import { digitsOnly, formatUsPhone } from '@app/utilities/inputFormat'
import { isoDatePart, isoTimePart, isoYear, joinDateTime, spacedToIsoDateTime, todayIsoDate, toInputDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, flagToBoolean, intToText, toArray, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AttendancePageState,
  CertificationPeriodInput,
  CertificationPeriodRow,
  CertificationPeriods,
  CertificationRange,
  LegacyCertificationListPage,
  LegacyCertificationSchoolsPage,
  LegacyOptionList,
  LegacyStaffLookupPage,
  LegacySubCategoryPage,
  LegacyTrainingAttendancePage,
  LegacyTrainingEventDetailsPage,
  LegacyTrainingEventListPage,
  LegacyTrainingRegistrationPage,
  LegacyTrainingSession,
  TrainingAttendance,
  TrainingEventDetails,
  TrainingEventFormValues,
  TrainingEventInput,
  TrainingEventSummary,
  TrainingOption,
  TrainingRegistration,
  TrainingRegistrations,
  TrainingSessionFormRow,
} from '../types/Training.types'

/** The page title of the Training page and the event form (the title of their toasts). */
export const TRAINING_TITLE = 'Training'

/** The page title of the event form when it adds an event. */
export const TRAINING_ADD_TITLE = 'Add Training Event'

/** The page title of the event form when it edits (or, without Read/Write, shows) an event. */
export const TRAINING_EDIT_TITLE = 'Edit Training Event'

/** The page title of the registrations page. */
export const TRAINING_REGISTRATIONS_TITLE = 'Training Registrations'

/** The page title of the attendance page. */
export const TRAINING_ATTENDANCE_TITLE = 'Training Attendance'

/** The routes of the Training screens (rule F-22; menu feature 55): every identity travels in `location.state`. */
export const TRAINING_PATHS = Object.freeze({
  list: '/training',
  add: '/add-training-event',
  edit: '/edit-training-event',
  registrations: '/training-registrations',
  attendance: '/training-attendance',
} as const)

/** The value of "All Schools" of the certification filter (the legacy `organizationId` -1). */
export const ALL_CERTIFICATION_SCHOOLS = '-1'

/** The legacy details page reads `-1` as "a new event" (only the lookups). */
export const NEW_TRAINING_EVENT_ID = -1

/** The legacy registration status of a registered person (any other status can be added back). */
const REGISTERED_STATUS = 0

/** The legacy `UpdateEventAttendance` user id that marks every registrant of the session. */
export const EVERY_ATTENDEE = -1

/** The time of a session start the legacy list sends as text, as a time input reads it (`yyyy-MM-dd HH:mm:ss` with a space in the details). */
const sessionInputTime = (value: string | null | undefined): string => toInputDateTime(spacedToIsoDateTime(value))

/** Digits of a US phone number: shaped only when there are exactly ten. */
const US_PHONE_DIGITS = 10

/** A phone as the legacy pages showed it: `(555) 123-4567` for ten digits, else as sent. */
const phoneText = (phone: string | null | undefined): string => (digitsOnly(phone).length === US_PHONE_DIGITS ? formatUsPhone(phone) : (phone ?? '').trim())

/** A positive id from `location.state` (`{ [name]: id }`), or `undefined`. */
const stateId = (state: unknown, name: string): number | undefined => {
  if (typeof state !== 'object' || state === null || !(name in state)) return undefined
  const value: unknown = (state as Record<string, unknown>)[name]
  return typeof value === 'number' ? toPositiveInt(String(value)) : undefined
}

/** The event id of the edit or registrations page, from `location.state` (`{ id }`). */
export const eventIdFromState = (state: unknown): number | undefined => stateId(state, 'id')

/** The session (and its event, for the way back) of the attendance page, from `location.state` (`{ sessionId, eventId }`). */
export const attendanceStateFrom = (state: unknown): AttendancePageState | undefined => {
  const sessionId = stateId(state, 'sessionId')
  return sessionId === undefined ? undefined : { sessionId, eventId: stateId(state, 'eventId') }
}

/** The options of a legacy option list (an option without a value is left out). */
const toOptions = (list: LegacyOptionList | undefined): TrainingOption[] =>
  toArray(list?.SelectOption).filter((option) => (option.Value ?? '').trim() !== '').map((option) => ({ value: option.Value ?? '', label: option.Display ?? option.Value ?? '' }))

/** The value the legacy answer marks as chosen (`''` when none is). */
const selectedValue = (list: LegacyOptionList | undefined): string => toArray(list?.SelectOption).find((option) => flagToBoolean(option.IsSelected))?.Value ?? ''

/** The events of the legacy answer, newest first (by id, as the legacy page sorted them: the procedure does not sort). */
export const toTrainingEvents = (data: LegacyTrainingEventListPage | null | undefined): TrainingEventSummary[] =>
  toArray(data?.TrainingEvents?.TrainingEvent)
    .map((event) => ({
      id: toPositiveInt(event.ID) ?? 0,
      title: event.Title ?? '',
      firstSession: event.StartDateTime ?? '',
      registrationStart: isoDatePart(event.RegistrationStartDate),
      registrationEnd: isoDatePart(event.RegistrationEndDate),
      sessions: toNumberOrUndefined(event.NumberOfSessions) ?? 0,
      capacity: toNumberOrUndefined(event.Capacity) ?? 0,
      registrations: toNumberOrUndefined(event.RegistrationCount) ?? 0,
    }))
    .filter((event) => event.id > 0)
    .sort((a, b) => b.id - a.id)

/** A new, empty session row. */
export const emptyTrainingSession = (): TrainingSessionFormRow => ({ sessionId: 0, startDateTime: '', endDateTime: '', creditHours: '', instructor: '', location: '' })

/** A new event form: registration opens and closes today (as the legacy page), nothing else chosen, no session. */
export const emptyTrainingEvent = (): TrainingEventFormValues => ({
  title: '',
  registrationStartDate: todayIsoDate(),
  registrationEndDate: todayIsoDate(),
  description: '',
  categoryId: '',
  subCategoryId: '',
  timeOfDayId: '',
  capacity: '',
  city: '',
  state: '',
  sessions: [],
})

/** A legacy session as a form row. */
const toSessionRow = (session: LegacyTrainingSession): TrainingSessionFormRow => ({
  sessionId: toPositiveInt(session.ID) ?? 0,
  startDateTime: sessionInputTime(session.StartDateTime),
  endDateTime: sessionInputTime(session.EndDateTime),
  creditHours: (session.CreditHours ?? '').trim(),
  instructor: session.Instructor ?? '',
  location: session.Location ?? '',
})

/** The add or edit page from the legacy answer; an add takes the first Time Type, as the legacy page did. */
export const toTrainingEventDetails = (data: LegacyTrainingEventDetailsPage | null | undefined): TrainingEventDetails => {
  const event = data?.TrainingEvent
  const found = toPositiveInt(event?.ID) !== undefined
  const timeOfDayOptions = toOptions(data?.TimeOfDays)
  const sessions = toArray(event?.Sessions?.TrainingEventSession).map(toSessionRow)
  const empty = emptyTrainingEvent()
  return {
    found,
    registrationCount: toNumberOrUndefined(event?.RegistrationCount) ?? 0,
    attendanceCount: toNumberOrUndefined(event?.AttendanceCount) ?? 0,
    capacity: found ? toPositiveInt(event?.Capacity) : undefined,
    savedSessions: sessions.filter((session) => session.sessionId > 0).map((session) => ({ id: session.sessionId, startDateTime: session.startDateTime })),
    values: found
      ? {
          title: event?.Title ?? '',
          registrationStartDate: isoDatePart(event?.RegistrationStartDate),
          registrationEndDate: isoDatePart(event?.RegistrationEndDate),
          description: event?.Description ?? '',
          categoryId: selectedValue(data?.Categories),
          subCategoryId: selectedValue(data?.SubCategories),
          timeOfDayId: selectedValue(data?.TimeOfDays),
          capacity: event?.Capacity ?? '',
          city: event?.City ?? '',
          state: event?.State ?? '',
          sessions,
        }
      : { ...empty, timeOfDayId: timeOfDayOptions[0]?.value ?? '' },
    categoryOptions: toOptions(data?.Categories),
    subCategoryOptions: toOptions(data?.SubCategories),
    timeOfDayOptions,
  }
}

/** The sub categories of a category from the legacy answer (none for `null`). */
export const toSubCategoryOptions = (data: LegacySubCategoryPage | null | undefined): TrainingOption[] => toOptions(data?.SubCategories)

/** A session time of a time input (`yyyy-MM-ddTHH:mm`) as the legacy save reads it (`yyyy-MM-ddTHH:mm:00`). */
const toApiSessionTime = (value: string): string => joinDateTime(isoDatePart(value), isoTimePart(value))

/** The body of the legacy save from the form (`eventId` 0 adds; a sub category the category does not have is sent as 0). */
export const toTrainingEventInput = (values: TrainingEventFormValues, id: number | undefined): TrainingEventInput => ({
  eventId: id ?? 0,
  title: values.title.trim(),
  categoryId: toPositiveInt(values.categoryId) ?? 0,
  subCategoryId: toPositiveInt(values.subCategoryId) ?? 0,
  description: values.description.trim(),
  capacity: toPositiveInt(values.capacity) ?? 0,
  city: values.city.trim(),
  state: values.state,
  timeOfDayId: toPositiveInt(values.timeOfDayId) ?? 0,
  registrationStartDate: values.registrationStartDate,
  registrationEndDate: values.registrationEndDate,
  sessions: values.sessions.map((session) => ({
    id: session.sessionId,
    instructor: session.instructor.trim(),
    location: session.location.trim(),
    startDateTime: toApiSessionTime(session.startDateTime),
    endDateTime: toApiSessionTime(session.endDateTime),
    creditHours: session.creditHours.trim(),
  })),
})

/** The registrations page from the legacy answer: the registrants (in the legacy order), their e-mails, and the schools of the whole-school actions. */
export const toTrainingRegistrations = (data: LegacyTrainingRegistrationPage | null | undefined): TrainingRegistrations => {
  const registrations = toArray(data?.Registrations?.TrainingEventRegistration)
    .map((row) => ({
      userId: toPositiveInt(row.ID) ?? 0,
      firstName: row.FirstName ?? '',
      lastName: row.LastName ?? '',
      school: row.OrganizationName ?? '',
      email: row.Email ?? '',
      phone: phoneText(row.Phone),
      teaches: row.Teaches ?? '',
      status: row.RegistrationStatus ?? '',
      isRegistered: toNumberOrUndefined(row.RegistrationStatusID) === REGISTERED_STATUS,
      attendanceCount: toNumberOrUndefined(row.AttendanceCount) ?? 0,
    }))
    .filter((row) => row.userId > 0)
  return {
    eventTitle: data?.TrainingEvent?.Title ?? '',
    registrations,
    emails: registrations.map((row) => row.email.trim()).filter((email) => email !== ''),
    schoolOptions: toOptions(data?.Schools),
  }
}

/** The staff of the "add individual staff" select (an entry without a name is left out: the legacy procedure drops its text). */
export const toStaffOptions = (data: LegacyStaffLookupPage | null | undefined): TrainingOption[] =>
  toArray(data?.items?.Lookup)
    .filter((entry) => toPositiveInt(entry.id) !== undefined && (entry.display ?? '').trim() !== '')
    .map((entry) => ({ value: entry.id ?? '', label: entry.display ?? '' }))
    .sort((a, b) => a.label.localeCompare(b.label))

/** The name of a registrant as a confirmation names the person (first and last name). */
export const registrantName = (row: { firstName: string; lastName: string }): string =>
  [row.firstName, row.lastName].map((part) => part.trim()).filter((part) => part !== '').join(' ')

/** The registrants of an event that hold a place (registration status 0). */
export const registeredCount = (registrations: readonly TrainingRegistration[]): number => registrations.filter((row) => row.isRegistered).length

/** The comma-joined user ids of the legacy `RegisterUsers`. */
export const toUsersList = (userIds: readonly string[]): string => userIds.join(',')

/** The attendance page from the legacy answer. */
export const toTrainingAttendance = (data: LegacyTrainingAttendancePage | null | undefined): TrainingAttendance => ({
  eventId: toPositiveInt(data?.TrainingEvent?.ID),
  sessionStart: data?.TrainingEventSession?.StartDateTime ?? '',
  attendees: toArray(data?.Registrations?.TrainingEventRegistration)
    .map((row) => ({
      userId: toPositiveInt(row.ID) ?? 0,
      firstName: row.FirstName ?? '',
      lastName: row.LastName ?? '',
      school: row.OrganizationName ?? '',
      email: row.Email ?? '',
      phone: phoneText(row.Phone),
      attended: flagToBoolean(row.AttendanceCount),
    }))
    .filter((row) => row.userId > 0),
})

/** The School filter of the certification tab: "All Schools" first, then the diocese's schools. */
export const toCertificationSchoolOptions = (data: LegacyCertificationSchoolsPage | null | undefined): TrainingOption[] => [
  { value: ALL_CERTIFICATION_SCHOOLS, label: 'All Schools' },
  ...toOptions(data?.Schools),
]

/** The years from `first` to `last` as options (none when the range is empty). */
const yearOptions = (first: number, last: number): TrainingOption[] =>
  Array.from({ length: Math.max(0, last - first + 1) }, (_, offset) => intToText(first + offset)).map((year) => ({ value: year, label: year }))

/** How far back and ahead the legacy page reached when the answer has no years: start up to this year + 5, end from 2000 to this year + 10. */
const CERTIFICATION_FALLBACK = Object.freeze({ startYearsAhead: 5, earliestEndYear: 2000, endYearsAhead: 10, startYearsBack: 10 } as const)

/**
 * The certification tab from the legacy answer. Every staff member is listed (the legacy page hid the people with no current period); a
 * person without one shows the diocese's default years and cannot be saved here (open question 32 of Inventory E). The rows carry the
 * user id and the period id, so a person with two current periods gets two rows.
 */
export const toCertificationPeriods = (data: LegacyCertificationListPage | null | undefined, today: string = todayIsoDate()): CertificationPeriods => {
  const thisYear = isoYear(today) ?? 0
  const maxStart = toPositiveInt(data?.MaximumStartYear) ?? thisYear + CERTIFICATION_FALLBACK.startYearsAhead
  const minEnd = toPositiveInt(data?.MinimumEndYear) ?? CERTIFICATION_FALLBACK.earliestEndYear
  const maxEnd = toPositiveInt(data?.MaximumEndYear) ?? thisYear + CERTIFICATION_FALLBACK.endYearsAhead
  const rows: CertificationPeriodRow[] = toArray(data?.CertificationPeriods?.CertificationPeriod)
    .map((row) => {
      const userId = toPositiveInt(row.UserID) ?? 0
      const periodId = toPositiveInt(row.ID) ?? 0
      const minStart = toPositiveInt(row.MinimumStartYear) ?? thisYear - CERTIFICATION_FALLBACK.startYearsBack
      return {
        key: `${String(userId)}-${String(periodId)}`,
        periodId,
        userId,
        name: [row.FirstName, row.LastName].map((part) => part?.trim() ?? '').filter((part) => part !== '').join(' '),
        school: row.OrganizationName ?? '',
        startYear: emptyToUndefined(row.StartYear) ?? '',
        endYear: emptyToUndefined(row.EndYear) ?? '',
        startYearOptions: yearOptions(minStart, maxStart),
      }
    })
    .filter((row) => row.userId > 0)
  return { rows, endYearOptions: yearOptions(minEnd, maxEnd) }
}

/** The years shown on a row: the ones the person chose on the page, else the saved ones. */
export const certificationRangeOf = (row: CertificationPeriodRow, edits: Readonly<Record<string, CertificationRange>>): CertificationRange =>
  edits[row.key] ?? { startYear: row.startYear, endYear: row.endYear }

/** The body of the legacy save of one row. */
export const toCertificationPeriodInput = (row: CertificationPeriodRow, range: CertificationRange): CertificationPeriodInput => ({
  certificationPageID: row.periodId,
  certificationPageUserID: row.userId,
  startYear: range.startYear,
  endYear: range.endYear,
})
