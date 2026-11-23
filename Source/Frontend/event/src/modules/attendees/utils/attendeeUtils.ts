import { errorMessage } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { ApiError } from '@app/config/httpClient'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AttendeeDetail,
  AttendeeEventPick,
  AttendeeEventPickQuery,
  AttendeeFormState,
  AttendeeFormValues,
  AttendeeInput,
  AttendeeQuery,
  AttendeeQuestion,
  AttendeeRow,
  AttendeeTicket,
  ImportOutcome,
  ImportResult,
  ImportRowError,
} from '../types/Attendee.types'
import { splitQuestionOptions } from '../validators/Attendee.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const ATTENDEE_PICK_PAGE_SIZE = 25

/** The HTTP status of an import the API refused with the list of row errors. */
const ROW_ERRORS_STATUS = 422

/** The name the downloaded import template is saved under (the API names it the same). */
export const ATTENDEE_TEMPLATE_FILE_NAME = 'AttendeeImportTemplate.xlsx'

/** The steps of the import page, in order. */
export const ATTENDEE_IMPORT_STEPS: string[] = ['Download Template', 'Upload', 'Result']

/** The `source` values of an attendee. */
const SOURCE_TEXT: Record<number, string> = { 1: 'Participant', 2: 'Staff', 3: 'Import' }

/** The Free / Paid filter: the option values and their labels. */
export const ATTENDEE_PAID_FILTER = Object.freeze({ paid: 'paid', free: 'free' } as const)

/** The options of the Free / Paid filter. */
export const ATTENDEE_PAID_OPTIONS: readonly Option[] = [
  { value: ATTENDEE_PAID_FILTER.paid, label: 'Paid' },
  { value: ATTENDEE_PAID_FILTER.free, label: 'Free' },
]

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The address of the attendee list of an event. */
export const attendeeListPath = (eventId: number): string => `/attendees?eventId=${String(eventId)}`

/** The edit identity of the router state, or `undefined` when the state holds no valid event (a page opened without the list). */
export const toAttendeeFormState = (state: unknown): AttendeeFormState | undefined => {
  const value = state as Partial<AttendeeFormState> | null | undefined
  const eventId = toPositiveInt(idToText(value?.eventId))
  if (eventId === undefined) return undefined
  return { eventId, id: toPositiveInt(idToText(value?.id)) }
}

/** The query of the attendee list from the event, the table state and the two filters (sort keys `name`, `ticket`, `email`, `checkedInAt`). */
export const toAttendeeQuery = (eventId: number | undefined, state: TableState, ticketFilter: string | null, paidFilter: string | null): AttendeeQuery => ({
  eventId: eventId ?? 0,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  ticketId: toPositiveInt(ticketFilter),
  isPaid: paidFilter === null ? undefined : paidFilter === ATTENDEE_PAID_FILTER.paid,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toAttendeeEventPickQuery = (search: string, tab: 0 | 1 = 0): AttendeeEventPickQuery => ({
  tab,
  pageNumber: 1,
  pageSize: ATTENDEE_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toAttendeeEventOptions = (items: readonly AttendeeEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The tickets of the event as the options of a select (the id as text). */
export const toTicketOptions = (items: readonly AttendeeTicket[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The values of a radio or dropdown question as the options of its control. */
export const toQuestionOptions = (question: AttendeeQuestion): Option[] => splitQuestionOptions(question.options).map((value) => ({ value, label: value }))

/** The form field name of the answer at `index` (one text per question, in the order of the questions). */
export const answerName = (index: number): `answers.${number}` => `answers.${index}`

/** The control id of the answer of a question, from its prefix (`txt`, `ddl`, `rdo`, `dtp`) and the question id. */
export const answerControlId = (prefix: string, question: AttendeeQuestion): string => `${prefix}AttendeeQuestion${String(question.id)}`

/** Who created the attendee, as the grid shows it. */
export const sourceText = (row: AttendeeRow): string => SOURCE_TEXT[row.source] ?? '-'

/** Free or Paid, as the grid shows it. */
export const pricingText = (row: AttendeeRow): string => (row.isPaid ? 'Paid' : 'Free')

/** The check-in moment as the grid shows it, or `Not Checked In`: the API time is UTC without a zone suffix, shown in the local time zone (as on the Check-In page). */
export const checkedInText = (row: AttendeeRow): string => (row.checkedInAt === null ? 'Not Checked In' : formatUtcDateTime(row.checkedInAt))

/** The full name of an attendee (`Mary Jones`), for a sentence. */
export const attendeeName = (row: AttendeeRow): string => `${row.firstName} ${row.lastName}`

/** The full name of an attendee as the grid shows it (`Jones, Mary`), the same as the Check-In grid. */
export const attendeeListName = (row: AttendeeRow): string => joinFilled([row.lastName, row.firstName])

/** True when the attendee may be deleted: added by staff or imported (not booked by a participant) and not checked in. The API checks it again. */
export const canDeleteAttendee = (row: AttendeeRow): boolean => row.source !== 1 && row.checkedInAt === null

/** A blank form: no ticket, no names and an empty answer for every question. */
export const emptyAttendee = (questions: readonly AttendeeQuestion[]): AttendeeFormValues => ({
  ticketId: '',
  firstName: '',
  lastName: '',
  email: '',
  answers: questions.map(() => ''),
})

/** Fills the form from the API detail: the saved attendee and its answers placed by question, or the blank form for an add. */
export const toFormValues = (detail: AttendeeDetail): AttendeeFormValues => {
  const { attendee, questions } = detail
  if (!attendee) return emptyAttendee(questions)
  return {
    ticketId: idToText(attendee.ticketId),
    firstName: attendee.firstName,
    lastName: attendee.lastName,
    email: attendee.email ?? '',
    answers: questions.map((question) => attendee.answers.find((item) => item.questionId === question.id)?.answer ?? ''),
  }
}

/** The body of an add (with the ticket) or an update (without it); a blank answer is left out. */
export const toInput = (values: AttendeeFormValues, questions: readonly AttendeeQuestion[], isNew: boolean): AttendeeInput => ({
  ticketId: isNew ? (toPositiveInt(values.ticketId) ?? 0) : undefined,
  firstName: values.firstName.trim(),
  lastName: values.lastName.trim(),
  email: emptyToUndefined(values.email) ?? null,
  answers: questions.flatMap((question, index) => {
    const answer = emptyToUndefined(values.answers[index])
    return answer === undefined ? [] : [{ questionId: question.id, answer }]
  }),
})

/** The row errors of a refused import (422), read from the API's answer; an empty list for any other error. */
export const importRowErrors = (error: unknown): ImportRowError[] => {
  if (!(error instanceof ApiError) || error.status !== ROW_ERRORS_STATUS) return []
  const data = (error.body as { resultData?: unknown } | undefined)?.resultData
  if (!Array.isArray(data)) return []
  return (data as unknown[]).flatMap((item) => {
    const { row, message } = (item ?? {}) as Partial<ImportRowError>
    return typeof row === 'number' && typeof message === 'string' ? [{ row, message }] : []
  })
}

/** True when the import was refused with a 422 (the step 3 shows the message and the rows). */
export const isImportRefusal = (error: unknown): boolean => error instanceof ApiError && error.status === ROW_ERRORS_STATUS

/** The outcome of a refused import for step 3: the API's message unchanged and its row errors. */
export const toFailureOutcome = (error: unknown): ImportOutcome => ({ failureMessage: errorMessage(error), rowErrors: importRowErrors(error) })

/** The outcome of an import that went through. */
export const toSuccessOutcome = (result: ImportResult): ImportOutcome => ({ result, rowErrors: [] })

/** `12 attendees imported.` (the count of the API). */
export const importedText = (result: ImportResult): string => `${String(result.importedCount)} ${result.importedCount === 1 ? 'attendee' : 'attendees'} imported.`

/** `2 e-mail addresses are used more than once.`, or `undefined` when there is no duplicate. */
export const duplicateEmailText = (result: ImportResult): string | undefined =>
  result.duplicateEmailCount > 0 ? `${String(result.duplicateEmailCount)} e-mail ${result.duplicateEmailCount === 1 ? 'address is' : 'addresses are'} used more than once.` : undefined
