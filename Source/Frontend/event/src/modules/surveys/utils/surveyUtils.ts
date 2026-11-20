import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import type { BadgeTone } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  SurveyAttendeePick,
  SurveyAttendeePickQuery,
  SurveyChoice,
  SurveyListView,
  SurveyListViewKey,
  SurveyEventLookup,
  SurveyEventPick,
  SurveyEventPickQuery,
  SurveyFormState,
  SurveyFormValues,
  SurveyInput,
  SurveyOptionValues,
  SurveyQuery,
  SurveyQuestionValues,
  SurveyReportOption,
  SurveyResultsState,
  SurveyRow,
  SurveyScopeQuery,
  SurveyDetail,
  SurveyShareInput,
  SurveyShareFormValues,
  SurveyTextAnswerQuery,
} from '../types/Survey.types'
import { SURVEY_CODES } from '../validators/Survey.validator'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event and attendee pickers. */
export const SURVEY_PICK_PAGE_SIZE = 25

/** The audiences the Event service accepts, in the order shown (the Donors audience belongs to the Donor service). */
export const SURVEY_AUDIENCES: readonly SurveyChoice[] = [
  { value: SURVEY_CODES.audienceParticipants, label: 'Participants', id: 'rdoSurveyAudienceParticipants' },
  { value: SURVEY_CODES.audienceStaff, label: 'Staff Questionnaire', id: 'rdoSurveyAudienceStaff' },
]

/** The tab the survey list opens on, and the answer for an unknown key. */
const EVENT_PARTICIPANTS_VIEW: SurveyListView = {
  key: 'eventParticipants', label: 'Event Participants', id: 'tabSurveyEventParticipants', scope: SURVEY_CODES.scopeEvent, audience: SURVEY_CODES.audienceParticipants, description: 'Surveys of one event, answered by the people who attend it. Use Filter By Event to see one event.' }

/** The tabs of the survey list, in the order shown: one tab for each combination of who the survey is for and who answers it. */
export const SURVEY_LIST_VIEWS: readonly SurveyListView[] = [
  EVENT_PARTICIPANTS_VIEW,
  { key: 'eventStaff', label: 'Event Staff', id: 'tabSurveyEventStaff', scope: SURVEY_CODES.scopeEvent, audience: SURVEY_CODES.audienceStaff, description: 'Questionnaires of one event, answered by the staff of the parish. Use Filter By Event to see one event.' },
  { key: 'defaultParticipants', label: 'Default Participants', id: 'tabSurveyDefaultParticipants', scope: SURVEY_CODES.scopeDefault, audience: SURVEY_CODES.audienceParticipants, description: 'Surveys that apply to every event, answered by the people who attend.' },
  { key: 'defaultStaff', label: 'Default Staff', id: 'tabSurveyDefaultStaff', scope: SURVEY_CODES.scopeDefault, audience: SURVEY_CODES.audienceStaff, description: 'Questionnaires that apply to every event, answered by the staff of the parish.' },
]

/** The tab of a key (the first one for an unknown key). */
export const surveyListView = (key: SurveyListViewKey): SurveyListView => SURVEY_LIST_VIEWS.find((item) => item.key === key) ?? EVENT_PARTICIPANTS_VIEW

/** The statuses of a survey, in the order shown. */
export const SURVEY_STATUSES: readonly SurveyChoice[] = [
  { value: SURVEY_CODES.statusDraft, label: 'Draft', id: 'ddlSurveyStatusDraft' },
  { value: SURVEY_CODES.statusPublished, label: 'Published', id: 'ddlSurveyStatusPublished' },
  { value: SURVEY_CODES.statusClosed, label: 'Closed', id: 'ddlSurveyStatusClosed' },
]

/** The question types of the API, in the order shown. */
export const SURVEY_QUESTION_TYPES: readonly SurveyChoice[] = [
  { value: SURVEY_CODES.questionText, label: 'Text', id: 'ddlQuestionTypeText' },
  { value: SURVEY_CODES.questionSingle, label: 'Single Choice', id: 'ddlQuestionTypeSingle' },
  { value: SURVEY_CODES.questionMultiple, label: 'Multiple Choice', id: 'ddlQuestionTypeMultiple' },
]

/** The label of a code of a fixed list (`2` of the statuses is `Published`); `''` for an unknown code. */
const labelOf = (choices: readonly SurveyChoice[], code: number): string => choices.find((choice) => choice.value === idToText(code))?.label ?? ''

/** The label of the audience of a survey. */
export const audienceLabel = (survey: Pick<SurveyRow, 'audience'>): string => labelOf(SURVEY_AUDIENCES, survey.audience)

/** The label of the status of a survey. */
export const statusLabel = (survey: Pick<SurveyRow, 'status'>): string => labelOf(SURVEY_STATUSES, survey.status)

/** The badge tone of the status of a survey: Draft neutral, Published success, Closed warning. */
export const statusTone = (survey: Pick<SurveyRow, 'status'>): BadgeTone => {
  if (idToText(survey.status) === SURVEY_CODES.statusPublished) return 'success'
  if (idToText(survey.status) === SURVEY_CODES.statusClosed) return 'warning'
  return 'neutral'
}

/** True when the survey is Published: only a published survey can be shared. */
export const isPublished = (survey: Pick<SurveyRow, 'status'>): boolean => idToText(survey.status) === SURVEY_CODES.statusPublished

/** True for a question that offers options (single or multiple choice). */
export const isChoiceType = (questionType: string): boolean => questionType === SURVEY_CODES.questionSingle || questionType === SURVEY_CODES.questionMultiple

/** The event of the survey as a list shows it: its name, or `Default Survey` for a survey of every event. */
export const eventText = (survey: Pick<SurveyRow, 'eventName'>): string => survey.eventName ?? 'Default Survey'

/** The creation moment of a survey as a list shows it. */
export const createdText = (survey: Pick<SurveyRow, 'createdAt'>): string => formatUtcDateTime(survey.createdAt)

/** The moment an answer or a response was submitted, as a table shows it. */
export const submittedText = (value: string): string => formatUtcDateTime(value)

/** The number of responses with its noun: `1 Response`, `2 Responses`. */
export const responseCountText = (count: number): string => `${String(count)} ${count === 1 ? 'Response' : 'Responses'}`

/** The edit identity of the router state of `/edit-survey`: the survey id, or `undefined` for the add form. */
export const toSurveyFormState = (state: unknown): SurveyFormState => {
  const value = state as Partial<SurveyFormState> | null | undefined
  return { id: toPositiveInt(idToText(value?.id)) }
}

/** The router state of `/survey-results` when it holds a survey (and, optionally, an event), else `undefined`. */
export const toResultsState = (state: unknown): SurveyResultsState | undefined => {
  const value = state as Partial<SurveyResultsState> | null | undefined
  const id = toPositiveInt(idToText(value?.id))
  if (id === undefined) return undefined
  return { id, eventId: toPositiveInt(idToText(value?.eventId)) }
}

/** The query of the survey list from the tab, the audience, the event filter and the table state (sort keys `title`, `created`). */
export const toSurveyQuery = (eventScope: number, audience: string, eventFilter: string | null, state: TableState): SurveyQuery => ({
  eventScope,
  audience: toPositiveInt(audience) ?? 1,
  eventId: eventScope === SURVEY_CODES.scopeEvent ? toPositiveInt(eventFilter) : undefined,
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of a list of one survey (results of an event or of every event) from the table state; `eventFilter` `'0'` or blank is every event. */
export const toScopeQuery = (id: number, eventFilter: string | null, state: TableState): SurveyScopeQuery => ({
  id,
  eventId: toPositiveInt(eventFilter),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the text answers of one question from the table state. */
export const toTextAnswerQuery = (id: number, questionId: number, eventFilter: string | null, state: TableState): SurveyTextAnswerQuery => ({
  ...toScopeQuery(id, eventFilter, state),
  questionId,
})

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toSurveyEventPickQuery = (search: string): SurveyEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: SURVEY_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The query of the attendee picker of the share dialog: the event, searched by the start of the typed text, the first page, by name. */
export const toSurveyAttendeePickQuery = (eventId: number, search: string): SurveyAttendeePickQuery => ({
  eventId,
  pageNumber: 1,
  pageSize: SURVEY_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toSurveyEventOptions = (items: readonly SurveyEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The events of the form as the options of the event select: `Default Survey` (every event) first, then the events. */
export const toFormEventOptions = (events: readonly SurveyEventLookup[]): Option[] => [
  { value: SURVEY_CODES.defaultEvent, label: 'Default Survey (Every Event)' },
  ...events.map((event) => ({ value: idToText(event.id), label: event.name })),
]

/** The events of the results filter of a default survey as the options of a select: `All Events` first, then the events. */
export const toResultEventOptions = (events: readonly SurveyEventLookup[]): Option[] => [
  { value: SURVEY_CODES.defaultEvent, label: 'All Events' },
  ...events.map((event) => ({ value: idToText(event.id), label: event.name })),
]

/** The name of an attendee of the share picker (`Mary Jones`). */
export const attendeeName = (attendee: Pick<SurveyAttendeePick, 'firstName' | 'lastName'>): string => `${attendee.firstName} ${attendee.lastName}`.trim()

/** The attendees of the search as the options of the share picker: the name, and the e-mail address (or that there is none) as the hint. */
export const toAttendeeOptions = (items: readonly SurveyAttendeePick[] | undefined): Option[] =>
  (items ?? []).map((item) => ({ value: idToText(item.id), label: attendeeName(item), description: item.email ?? 'No Email Address' }))

/** The body of a share: the attendee ids, the subject and the message. */
export const toShareInput = (values: SurveyShareFormValues): SurveyShareInput => ({
  attendeeIds: values.attendeeIds.map((id) => toPositiveInt(id) ?? 0),
  subject: values.subject.trim(),
  message: values.message.trim(),
})

/** A new share form for the event of the survey (`'0'` for a default survey: the dialog asks for the event). */
export const emptyShare = (eventId: number | null): SurveyShareFormValues => ({ eventId: eventId === null ? SURVEY_CODES.defaultEvent : idToText(eventId), attendeeIds: [], subject: '', message: '' })

/** The label of one option of the results: its text and how many answers chose it (`Yes (12)`). */
export const optionCountLabel = (option: SurveyReportOption): string => `${option.text} (${idToText(option.count) || '0'})`

/** An empty option of the builder. */
export const emptyOption = (): SurveyOptionValues => ({ serverId: 0, text: '' })

/** An empty question of the builder: a required text question. */
export const emptyQuestion = (): SurveyQuestionValues => ({ serverId: 0, text: '', questionType: SURVEY_CODES.questionText, isRequired: true, options: [] })

/** A new form: a Draft survey for the participants of the parish (a default survey), with one empty question. */
export const emptySurvey = (): SurveyFormValues => ({
  title: '',
  eventId: SURVEY_CODES.defaultEvent,
  audience: SURVEY_CODES.audienceParticipants,
  status: SURVEY_CODES.statusDraft,
  questions: [emptyQuestion()],
})

/** Fills the edit form from the API survey. */
export const toFormValues = (survey: SurveyDetail): SurveyFormValues => ({
  title: survey.title,
  eventId: survey.eventId === null ? SURVEY_CODES.defaultEvent : idToText(survey.eventId),
  audience: idToText(survey.audience),
  status: idToText(survey.status),
  questions: survey.questions.map((question) => ({
    serverId: question.id,
    text: question.text,
    questionType: idToText(question.questionType),
    isRequired: question.isRequired,
    options: question.options.map((option) => ({ serverId: option.id, text: option.text })),
  })),
})

/** The body of an add or an update: the whole survey in the order shown; a text question is sent without options. */
export const toInput = (values: SurveyFormValues): SurveyInput => ({
  title: values.title.trim(),
  eventId: toPositiveInt(values.eventId) ?? null,
  audience: toPositiveInt(values.audience) ?? 0,
  status: toPositiveInt(values.status) ?? 0,
  questions: values.questions.map((question) => ({
    id: question.serverId,
    text: question.text.trim(),
    questionType: toPositiveInt(question.questionType) ?? 0,
    isRequired: question.isRequired,
    options: isChoiceType(question.questionType) ? question.options.map((option) => ({ id: option.serverId, text: option.text.trim() })) : [],
  })),
})
