import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

/** A survey as a list shows it (`Survey/GetSurveys`). `audience`: 1 Participants, 3 Staff Questionnaire (the staff of the parish answer); `status`: 1 Draft, 2 Published, 3 Closed. */
export interface SurveyRow {
  id: number
  title: string
  /** The event of an event survey; `null` for a default survey of the parish. */
  eventId: number | null
  eventName: string | null
  audience: number
  status: number
  hasImage: boolean
  questionCount: number
  responseCount: number
  createdAt: string
}

/** One option of a choice question. */
export interface SurveyOption {
  id: number
  text: string
}

/** One question of a survey: `questionType` 1 Text, 2 Single Choice, 3 Multiple Choice; a text question has no options. */
export interface SurveyQuestion {
  id: number
  text: string
  questionType: number
  isRequired: boolean
  options: SurveyOption[]
}

/** A survey with its questions (`Survey/GetSurveyById`); `isLocked` is true once a response exists: only the title, the status and the image may change. */
export interface SurveyDetail extends SurveyRow {
  isLocked: boolean
  questions: SurveyQuestion[]
}

/** An event of the parish for the event picker of the form. */
export interface SurveyEventLookup {
  id: number
  name: string
}

/** The answer of `Survey/GetSurveyById`: the survey (`null` for `id=0`, the blank form) and the events of the parish. */
export interface SurveyEdit {
  survey: SurveyDetail | null
  events: SurveyEventLookup[]
}

/** The query of the survey list: one tab (`eventScope` 1 Event Surveys, 2 Default Surveys), the audience and the optional event filter; sort keys `title`, `created`. */
export interface SurveyQuery extends PageQuery {
  eventScope: number
  audience: number
  eventId?: number
}

/** The option of a question in the body of a save; `id` 0 is a new option. */
export interface SurveyOptionInput {
  id: number
  text: string
}

/** The question in the body of a save; `id` 0 is a new question. */
export interface SurveyQuestionInput {
  id: number
  text: string
  questionType: number
  isRequired: boolean
  options: SurveyOptionInput[]
}

/** The body of `Survey/SaveSurvey` and `Survey/UpdateSurvey`: the whole survey; the parish and the user are never sent. */
export interface SurveyInput {
  title: string
  eventId: number | null
  audience: number
  status: number
  questions: SurveyQuestionInput[]
}

/** The option of a question in the form; `serverId` is the id of a stored option, 0 for a new one. */
export interface SurveyOptionValues {
  serverId: number
  text: string
}

/** The question in the form; `serverId` is the id of a stored question, 0 for a new one, and the type is the text of the radio group. */
export interface SurveyQuestionValues {
  serverId: number
  text: string
  questionType: string
  isRequired: boolean
  options: SurveyOptionValues[]
}

/** The values of the survey form; `eventId` `'0'` is a default survey, the other codes are the texts of the selects. */
export interface SurveyFormValues {
  title: string
  eventId: string
  audience: string
  status: string
  questions: SurveyQuestionValues[]
}

/** The four views of the survey list, one tab each: who the survey is for (an event or every event) and who answers it (participants or staff). */
export type SurveyListViewKey = 'eventParticipants' | 'eventStaff' | 'defaultParticipants' | 'defaultStaff'

/** One tab of the survey list: its key, label and id, the API codes it asks for and the line that says what it shows. */
export interface SurveyListView {
  key: SurveyListViewKey
  label: string
  id: string
  /** The `eventScope` the list is asked for (1 event surveys, 2 default surveys). */
  scope: number
  /** The audience code the list is asked for. */
  audience: string
  /** What the tab shows, for the line under the page title. */
  description: string
}

/** One choice of a fixed list of the API: the value as text, its label and the id of its control. */
export interface SurveyChoice {
  value: string
  label: string
  id: string
}

/** The edit identity in the router state of `/edit-survey` (a page opened without it is the add form). */
export interface SurveyFormState {
  id?: number
}

/** The router state of `/survey-results`: the survey and, for a default survey, the event the results start with. */
export interface SurveyResultsState {
  id: number
  eventId?: number
}

/** The count of one option in the results. */
export interface SurveyReportOption {
  id: number
  text: string
  count: number
}

/** One question in the results: the responses that answered it and the option counts (empty for a text question). */
export interface SurveyReportQuestion {
  id: number
  text: string
  questionType: number
  answerCount: number
  options: SurveyReportOption[]
}

/** The results of a survey (`Survey/GetSurveyResults`). */
export interface SurveyReport {
  surveyId: number
  title: string
  eventId: number | null
  responseCount: number
  questions: SurveyReportQuestion[]
}

/** The query of a list of one survey: the survey and the optional event (a default survey is read per event or for all events). */
export interface SurveyScopeQuery extends PageQuery {
  id: number
  eventId?: number
}

/** The query of the text answers of one question. */
export interface SurveyTextAnswerQuery extends SurveyScopeQuery {
  questionId: number
}

/** One text answer. */
export interface SurveyTextAnswer {
  answerText: string
  submittedAt: string
}

/** One respondent of a survey. */
export interface SurveyRespondent {
  responseId: number
  name: string
  email: string | null
  eventName: string
  submittedAt: string
}

/** The body of `Survey/ShareSurvey`; the survey and the event travel in the query string and the e-mail addresses are resolved by the server. */
export interface SurveyShareInput {
  attendeeIds: number[]
  subject: string
  message: string
}

/** The answer of the share: the attendees recorded and the status of the recorded invitations (`Not Sent` while mail is off). */
export interface SurveyShareResult {
  recorded: number
  status: string
}

/** The values of the share dialog: the event (`'0'` until chosen), the attendee ids as text, the subject and the message. */
export interface SurveyShareFormValues {
  eventId: string
  attendeeIds: string[]
  subject: string
  message: string
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface SurveyEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface SurveyEventPickQuery extends PageQuery {
  tab: 0
}

/** An attendee of the picker of the share dialog (`Attendee/GetAttendees`): the name and the e-mail are read. */
export interface SurveyAttendeePick {
  id: number
  firstName: string
  lastName: string
  email: string | null
}

/** The query of the attendee picker: the event, searched by the start of the name or e-mail, sorted by name. */
export interface SurveyAttendeePickQuery extends PageQuery {
  eventId: number
}

/** One page of the attendees of an event (the header of the page is not read). */
export type SurveyAttendeePickPage = PagedResult<SurveyAttendeePick>

/** One attendee who was sent a survey and has not answered it (`Survey/GetSurveyPending`). */
export interface SurveyPending {
  attendeeId: number
  name: string
  email: string | null
  eventName: string
  invitedAt: string
}
