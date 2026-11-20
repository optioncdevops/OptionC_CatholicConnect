import type { Option } from '@app/components/form'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  RegistrationChoice,
  RegistrationEventPick,
  RegistrationEventPickQuery,
  RegistrationForm,
  RegistrationFormInput,
  RegistrationFormValues,
  RegistrationQuestionFormValues,
  RegistrationSettings,
  RegistrationSettingsFormValues,
  RegistrationSettingsInput,
  RegistrationTab,
} from '../types/Registration.types'
import { REGISTRATION_INPUT_TYPES, REGISTRATION_OPTION_SEPARATOR, needsOptions } from '../validators/Registration.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const REGISTRATION_PICK_PAGE_SIZE = 25

/** The input types of the API, in the order shown. */
export const INPUT_TYPES: readonly RegistrationChoice[] = [
  { value: REGISTRATION_INPUT_TYPES.text, label: 'Text' },
  { value: REGISTRATION_INPUT_TYPES.radio, label: 'Radio Button' },
  { value: REGISTRATION_INPUT_TYPES.dropdown, label: 'Dropdown' },
  { value: REGISTRATION_INPUT_TYPES.date, label: 'Date' },
  { value: REGISTRATION_INPUT_TYPES.email, label: 'Email' },
  { value: REGISTRATION_INPUT_TYPES.phone, label: 'Phone' },
  { value: REGISTRATION_INPUT_TYPES.number, label: 'Number' },
]

/** The tabs of the page, in the order shown. */
export const REGISTRATION_TABS: readonly { key: RegistrationTab; id: string; label: string }[] = [
  { key: 'form', id: 'tabRegistrationForm', label: 'Registration Form' },
  { key: 'settings', id: 'tabRegistrationSettings', label: 'Registration Settings' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The Tickets page of an event (`/tickets?eventId=12`): the step after the registration form, as a shortcut. */
export const ticketsLink = (eventId: number): string => `/tickets?eventId=${idToText(eventId)}`

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toRegistrationEventPickQuery = (search: string): RegistrationEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: REGISTRATION_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toRegistrationEventOptions = (items: readonly RegistrationEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The input types as the options of a select. */
export const toInputTypeOptions = (): Option[] => INPUT_TYPES.map((choice) => ({ value: choice.value, label: choice.label }))

/** A new question row: a text field, not required. */
export const emptyQuestion = (): RegistrationQuestionFormValues => ({ questionId: 0, label: '', inputType: REGISTRATION_INPUT_TYPES.text, options: '', isRequired: false })

/** Fills the form editor from the API form (the questions in their order). */
export const toFormValues = (form: RegistrationForm): RegistrationFormValues => ({
  title: form.title ?? '',
  description: form.description ?? '',
  questions: form.questions.map((question) => ({
    questionId: question.id,
    label: question.label,
    inputType: idToText(question.inputType),
    options: question.options ?? '',
    isRequired: question.isRequired,
  })),
})

/** The values of a radio button or a dropdown, trimmed and joined again; `null` for the other input types. */
const toOptions = (question: RegistrationQuestionFormValues): string | null =>
  needsOptions(question.inputType)
    ? question.options.split(REGISTRATION_OPTION_SEPARATOR).map((value) => value.trim()).join(REGISTRATION_OPTION_SEPARATOR)
    : null

/** The body of a save of the whole form: the questions in the order of the editor, a new one with id 0. */
export const toFormInput = (values: RegistrationFormValues): RegistrationFormInput => ({
  title: emptyToUndefined(values.title.trim()) ?? null,
  description: emptyToUndefined(values.description.trim()) ?? null,
  questions: values.questions.map((question) => ({
    id: question.questionId,
    label: question.label.trim(),
    inputType: toPositiveInt(question.inputType) ?? 0,
    options: toOptions(question),
    isRequired: question.isRequired,
  })),
})

/** Fills the settings form from the API settings. */
export const toSettingsFormValues = (settings: RegistrationSettings): RegistrationSettingsFormValues => ({
  isRegistrationEnabled: settings.isRegistrationEnabled,
  startDate: settings.startDate ?? '',
  endDate: settings.endDate ?? '',
  maxRegistrations: settings.maxRegistrations,
})

/**
 * The registration period offered when registration is switched on and no dates were entered: from today until the event starts (until the event ends
 * when it has started already); never later than the end of the event, so the organiser only changes it when needed.
 */
export const defaultRegistrationPeriod = (settings: Pick<RegistrationSettings, 'eventStartDate' | 'eventEndDate'>, today: string = todayIsoDate()): { startDate: string; endDate: string } => {
  const lastDay = settings.eventEndDate
  const startDate = today > lastDay ? lastDay : today
  const endDate = settings.eventStartDate >= startDate ? settings.eventStartDate : lastDay
  return { startDate, endDate }
}

/** The body of a save of the settings: the dates only when registration is on (the API clears them when it is off). */
export const toSettingsInput = (values: RegistrationSettingsFormValues): RegistrationSettingsInput => ({
  isRegistrationEnabled: values.isRegistrationEnabled,
  startDate: values.isRegistrationEnabled ? (emptyToUndefined(values.startDate) ?? null) : null,
  endDate: values.isRegistrationEnabled ? (emptyToUndefined(values.endDate) ?? null) : null,
  maxRegistrations: values.maxRegistrations ?? 0,
})
