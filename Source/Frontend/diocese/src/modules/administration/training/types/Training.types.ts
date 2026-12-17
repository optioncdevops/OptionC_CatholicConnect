/**
 * Types of the Training pages (training events, their registrations and attendance, and the PD Certification Periods tab). The data comes
 * from the legacy OptionC Diocese API through the Diocese API's forwarder (`/diocese/api/v1/Legacy/Training/...` and
 * `/Legacy/CertificationPeriods/...`). Inside `resultData` the legacy API sends the XML of its procedures turned into JSON
 * (Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md, sections 7 to 21): PascalCase names (the staff lookup is
 * lower case), every value as text, a missing value left out, a one-item list as the item itself, `null` when there is nothing. The
 * `Legacy*` types describe that answer; the other types are what the pages show (built in `utils/trainingUtils.ts`).
 */

//#region Legacy answers

/** One legacy option of a select (`IsSelected` only where the procedure marks the chosen one). */
export interface LegacySelectOption {
  Value?: string
  Display?: string
  IsSelected?: string
}

/** A legacy option list (`{ SelectOption: ... }`). */
export interface LegacyOptionList {
  SelectOption?: LegacySelectOption | LegacySelectOption[]
}

/** One legacy event of the list (`StartDateTime` is the first session, ISO; the registration dates `yyyy-MM-dd`). */
export interface LegacyTrainingEventRow {
  ID: string
  Title?: string
  Capacity?: string
  City?: string
  State?: string
  NumberOfSessions?: string
  StartDateTime?: string
  RegistrationStartDate?: string
  RegistrationEndDate?: string
  RegistrationCount?: string
}

/** The legacy `Training/GetEventList` answer (`null` when there is no event). */
export interface LegacyTrainingEventListPage {
  TrainingEvents?: { TrainingEvent?: LegacyTrainingEventRow | LegacyTrainingEventRow[] }
}

/** One legacy session of an event (`StartDateTime` / `EndDateTime` as `yyyy-MM-dd HH:mm:ss`, with a space; `CreditHours` such as `"3.00"`). */
export interface LegacyTrainingSession {
  ID?: string
  Instructor?: string
  Location?: string
  StartDateTime?: string
  EndDateTime?: string
  CreditHours?: string
}

/** The legacy event of the details page. */
export interface LegacyTrainingEvent {
  ID?: string
  Title?: string
  Description?: string | null
  Capacity?: string
  City?: string
  StateID?: string
  State?: string
  RegistrationStartDate?: string
  RegistrationEndDate?: string
  RegistrationCount?: string
  AttendanceCount?: string
  Sessions?: { TrainingEventSession?: LegacyTrainingSession | LegacyTrainingSession[] }
}

/** The legacy `Training/GetEventDetails` answer: the lookups (sub-categories only for the event's category) and the event (missing for an add, unknown or foreign event). */
export interface LegacyTrainingEventDetailsPage {
  Categories?: LegacyOptionList
  SubCategories?: LegacyOptionList
  TimeOfDays?: LegacyOptionList
  TrainingEvent?: LegacyTrainingEvent
}

/** The legacy `Training/GetSubCategories` answer (`null` when the category has none). */
export interface LegacySubCategoryPage {
  SubCategories?: LegacyOptionList
}

/** One legacy registrant (of the registrations page, and of the attendance page with `AttendanceCount` `"1"` / `"0"` for the session). */
export interface LegacyTrainingRegistration {
  ID: string
  FirstName?: string
  LastName?: string
  OrganizationName?: string
  Email?: string
  Phone?: string
  RegistrationStatusID?: string
  RegistrationStatus?: string
  Teaches?: string
  AttendanceCount?: string
}

/** The legacy `Training/GetEventRegistrations` answer. */
export interface LegacyTrainingRegistrationPage {
  Registrations?: { TrainingEventRegistration?: LegacyTrainingRegistration | LegacyTrainingRegistration[] }
  TrainingEvent?: { ID?: string; Title?: string }
  Schools?: LegacyOptionList
}

/** One legacy staff lookup entry (lower-case names; `display` is missing when a part of the name is missing). */
export interface LegacyStaffLookup {
  id?: string
  display?: string
}

/** The legacy `Training/GetStaffLookup` answer: every enabled staff member of the diocese's schools. */
export interface LegacyStaffLookupPage {
  items?: { Lookup?: LegacyStaffLookup | LegacyStaffLookup[] }
}

/** The legacy `Training/GetEventAttendance` answer. */
export interface LegacyTrainingAttendancePage {
  Registrations?: { TrainingEventRegistration?: LegacyTrainingRegistration | LegacyTrainingRegistration[] }
  TrainingEvent?: { ID?: string }
  TrainingEventSession?: { ID?: string; StartDateTime?: string }
}

/** The legacy `CertificationPeriods/GetCertificationPeriodsList` answer: the schools of the filter. */
export interface LegacyCertificationSchoolsPage {
  Schools?: LegacyOptionList
}

/** One legacy staff member's certification period (`ID` is missing when the person has no current period). */
export interface LegacyCertificationPeriod {
  UserID?: string
  FirstName?: string
  LastName?: string
  OrganizationName?: string
  StartYear?: string
  EndYear?: string
  MinimumStartYear?: string
  ID?: string
}

/** The legacy `CertificationPeriods/GetCertificationList` answer. */
export interface LegacyCertificationListPage {
  MaximumEndYear?: string
  MinimumEndYear?: string
  MaximumStartYear?: string
  CertificationPeriods?: { CertificationPeriod?: LegacyCertificationPeriod | LegacyCertificationPeriod[] }
}

//#endregion

//#region Page types

/** An option of a select. */
export interface TrainingOption {
  value: string
  label: string
}

/** An event as the list shows it. */
export interface TrainingEventSummary {
  id: number
  title: string
  /** The first session's start (ISO). */
  firstSession: string
  registrationStart: string
  registrationEnd: string
  sessions: number
  capacity: number
  registrations: number
}

/** One session of the event form (`sessionId` 0 for a new one; the times as `yyyy-MM-ddTHH:mm`). */
export interface TrainingSessionFormRow {
  sessionId: number
  startDateTime: string
  endDateTime: string
  creditHours: string
  instructor: string
  location: string
}

/** The values of the event form (ids and numbers as text, dates `yyyy-MM-dd`, the description as HTML). */
export interface TrainingEventFormValues {
  title: string
  registrationStartDate: string
  registrationEndDate: string
  description: string
  categoryId: string
  subCategoryId: string
  timeOfDayId: string
  capacity: string
  city: string
  state: string
  sessions: TrainingSessionFormRow[]
}

/** A saved session of the event, for the Record Attendance menu. */
export interface SavedTrainingSession {
  id: number
  startDateTime: string
}

/** The add or edit page from the legacy answer. */
export interface TrainingEventDetails {
  /** Whether the event is the diocese's (an add has none). */
  found: boolean
  registrationCount: number
  /** Sessions attended across the event (legacy `AttendanceCount`); a removed session with attendance is kept by the legacy save. */
  attendanceCount: number
  /** The saved capacity (undefined for an add). */
  capacity: number | undefined
  savedSessions: SavedTrainingSession[]
  values: TrainingEventFormValues
  categoryOptions: TrainingOption[]
  subCategoryOptions: TrainingOption[]
  timeOfDayOptions: TrainingOption[]
}

/** One session of the legacy save (`TrainingInputs.SessionSave`, camelCase JSON; the times `yyyy-MM-ddTHH:mm:00`). */
export interface TrainingSessionInput {
  id: number
  instructor: string
  location: string
  startDateTime: string
  endDateTime: string
  creditHours: string
}

/** The body of the legacy `Training/SaveEvent` (`TrainingInputs.EventSave`; `eventId` 0 adds). */
export interface TrainingEventInput {
  eventId: number
  title: string
  categoryId: number
  subCategoryId: number
  description: string
  capacity: number
  city: string
  state: string
  timeOfDayId: number
  registrationStartDate: string
  registrationEndDate: string
  sessions: TrainingSessionInput[]
}

/** One registrant of an event. */
export interface TrainingRegistration {
  userId: number
  firstName: string
  lastName: string
  school: string
  email: string
  phone: string
  teaches: string
  status: string
  /** Registration status 0 (registered); any other status (wait-listed, cancelled) can be added back. */
  isRegistered: boolean
  /** Sessions of the event the person attended; a person who attended cannot be unregistered. */
  attendanceCount: number
}

/** The registrations page. */
export interface TrainingRegistrations {
  eventTitle: string
  registrations: TrainingRegistration[]
  emails: string[]
  schoolOptions: TrainingOption[]
}

/** The body of the legacy `Training/RegisterUsers`: the user ids joined by commas. */
export interface RegisterUsersInput {
  eventId: number
  usersList: string
}

/** The body of the legacy `Training/UpdateEventRegistration` (`remove` true unregisters, false adds a registration back). */
export interface UpdateRegistrationInput {
  eventId: number
  userId: number
  remove: boolean
}

/** The body of the legacy `Training/UpdateEventRegistrationSchool` (the whole staff of one school). */
export interface UpdateRegistrationSchoolInput {
  eventId: number
  organizationId: number
  remove: boolean
}

/** One registrant of a session's attendance. */
export interface TrainingAttendee {
  userId: number
  firstName: string
  lastName: string
  school: string
  email: string
  phone: string
  attended: boolean
}

/** The attendance page. */
export interface TrainingAttendance {
  eventId: number | undefined
  sessionStart: string
  attendees: TrainingAttendee[]
}

/** The body of the legacy `Training/UpdateEventAttendance` (`userId` -1 marks every registrant of the session). */
export interface UpdateAttendanceInput {
  eventSessionId: number
  userId: number
  attended: boolean
}

/** The identity the attendance page receives in `location.state`. */
export interface AttendancePageState {
  sessionId: number
  eventId: number | undefined
}

/** One staff member's certification period. */
export interface CertificationPeriodRow {
  key: string
  /** The current period's id; 0 when the person has none (the row then shows the diocese's default years). */
  periodId: number
  userId: number
  name: string
  school: string
  startYear: string
  endYear: string
  startYearOptions: TrainingOption[]
}

/** The PD Certification Periods tab. */
export interface CertificationPeriods {
  rows: CertificationPeriodRow[]
  endYearOptions: TrainingOption[]
}

/** The years chosen on one row. */
export interface CertificationRange {
  startYear: string
  endYear: string
}

/** The body of the legacy `CertificationPeriods/UpdateCertificationPeriodsList` (the years as text). */
export interface CertificationPeriodInput {
  certificationPageID: number
  certificationPageUserID: number
  startYear: string
  endYear: string
}

//#endregion
