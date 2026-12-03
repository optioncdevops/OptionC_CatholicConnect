import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The event header of the registration reads: the name and whether the event is Completed (every write refused, 409). */
export interface RegistrationEventHeader {
  eventName: string
  isCompleted: boolean
}

/** The registration settings of an event (`Registration/GetRegistrationSettings`); the defaults when nothing was saved. */
export interface RegistrationSettings extends RegistrationEventHeader {
  eventStartDate: string
  /** The registration period may not end after this date (`yyyy-MM-dd`). */
  eventEndDate: string
  isRegistrationEnabled: boolean
  startDate: string | null
  endDate: string | null
  /** At least 1 while registration is open (0 only while it is off). */
  maxRegistrations: number
  /** The number of participants of the event: the most registrations may not exceed it (0 when none is set). */
  eventCapacity: number
}

/** The body of `Registration/SaveRegistrationSettings`; the dates are `null` when registration is off. */
export interface RegistrationSettingsInput {
  isRegistrationEnabled: boolean
  startDate: string | null
  endDate: string | null
  maxRegistrations: number
}

/** The values of the settings form; an empty date is `''`. */
export interface RegistrationSettingsFormValues {
  isRegistrationEnabled: boolean
  startDate: string
  endDate: string
  maxRegistrations?: number
}

/** A custom question of the registration form. */
export interface RegistrationQuestion {
  id: number
  label: string
  /** 1 Text, 2 Radio Button, 3 Dropdown, 4 Date. */
  inputType: number
  /** The comma separated values of a radio button or a dropdown; `null` for the other types. */
  options: string | null
  isRequired: boolean
  sortOrder: number
}

/** The registration form of an event (`Registration/GetRegistrationForm`): the header, the title, the description and the questions in their order. */
export interface RegistrationForm extends RegistrationEventHeader {
  /** False when the Registration Form module is switched off in the Event Settings of the event: every write is refused (409). */
  isModuleEnabled: boolean
  /** True when the event has attendees: the questions are locked (a change or a delete is refused with 409); the title and the description may still change. */
  hasRegistrations: boolean
  title: string | null
  description: string | null
  questions: RegistrationQuestion[]
}

/** A question of the body of `Registration/SaveRegistrationForm`: a kept question sends its id, a new one 0. */
export interface RegistrationQuestionInput {
  id: number
  label: string
  inputType: number
  options: string | null
  isRequired: boolean
}

/** The body of `Registration/SaveRegistrationForm`: the whole form, the questions in their order (a question not sent is removed). */
export interface RegistrationFormInput {
  title: string | null
  description: string | null
  questions: RegistrationQuestionInput[]
}

/** One question row of the form editor; `questionId` is the saved id (0 for a new row: `id` is the field-array key of react-hook-form). */
export interface RegistrationQuestionFormValues {
  questionId: number
  label: string
  inputType: string
  options: string
  isRequired: boolean
}

/** The values of the form editor. */
export interface RegistrationFormValues {
  title: string
  description: string
  questions: RegistrationQuestionFormValues[]
}

/** One choice of a fixed list of the API (input type): the value as text and its label. */
export interface RegistrationChoice {
  value: string
  label: string
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface RegistrationEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface RegistrationEventPickQuery extends PageQuery {
  tab: 0
}

/** What the page asks of one of its two boxes (the form, the settings) so that one Save and one Cancel serve both. */
export interface RegistrationSectionHandle {
  /** Validates and saves the box; true when it saved (or the box is read only), false when a rule or the API refused it. */
  save: () => Promise<boolean>
  /** True when the box has an unsaved change. */
  isDirty: () => boolean
  /** Leaves the page, asking first when the box has an unsaved change. */
  requestLeave: () => void
}
