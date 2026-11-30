import type { PageQuery } from '@app/api/unwrapEnvelope'

//#region Survey lists (Admin)

/** The columns every survey card shows: the survey, its event and whether it has an image (`Survey/GetImage`). */
export interface SurveyCardBase {
  surveyId: number
  surveyTitle: string
  eventId: number
  eventName: string
  hasImage: boolean
}

/** One event survey of the Admin's organisation (`Survey/GetList`). */
export interface SurveySummary extends SurveyCardBase {
  questionCount: number
  answeredCount: number
  /** No donor answered the survey yet, so it may be deleted. */
  canDelete: boolean
}

/** One event of the organisation answered with the default survey (`Survey/GetDefaultSurveyEvents`). */
export interface DefaultSurveyEvent extends SurveyCardBase {
  respondentCount: number
}

/** One event of the Events select of the editor: an event of the organisation without a live survey (`Survey/GetEventPicker`). */
export interface SurveyEventOption {
  eventId: number
  eventName: string
}

/** The organisation's default survey id (`Survey/GetDefault`, Admin): 0 while none exists. */
export interface DefaultSurveyKey {
  surveyId: number
}

//#endregion

//#region Survey detail (editor)

/** One option of a choice question, in its order. */
export interface SurveyOption {
  optionId: number
  questionId: number
  optionText: string
  sortOrder: number
}

/** One question of the editor (`Survey/GetById`): 1 Textbox, 2 Single Choice, 3 Multiple Choice; `hasAnswers` when donors answered it. */
export interface SurveyQuestion {
  questionId: number
  questionText: string
  questionType: number
  sortOrder: number
  hasAnswers: boolean
  options: SurveyOption[]
}

/** A survey with its questions (`Survey/GetById`). */
export interface SurveyDetail {
  surveyId: number
  surveyTitle: string
  eventId: number
  eventName: string
  isDefault: boolean
  hasImage: boolean
  questions: SurveyQuestion[]
}

//#endregion

//#region Editor inputs

/** One question of a Create or Update body, in display order (`questionId` 0 = new). */
export interface SurveyQuestionInput {
  questionId: number
  questionText: string
  questionType: number
  options: { optionText: string }[]
}

/** The body of `Survey/Create` (the Admin names the event, or leaves it out for his organisation's default survey). */
export interface SurveyCreateInput {
  eventId?: number
  surveyTitle: string
  questions: SurveyQuestionInput[]
}

/** The body of `Survey/Update` (an omitted question is deleted; the event cannot change). */
export interface SurveyUpdateInput {
  surveyId: number
  surveyTitle: string
  questions: SurveyQuestionInput[]
}

/** The answer of `Survey/Create`. */
export interface SurveySaved {
  outcome: number
  surveyId: number
}

/** The organisation's survey switches (`SurveySetting/Get` and `SurveySetting/Save`): exactly one is enabled on a save. */
export interface SurveySetting {
  isDefaultEnabled: boolean
  isEventEnabled: boolean
}

//#endregion

//#region Answering (Donor)

/** One option of a question to answer. */
export interface AnswerOption {
  optionId: number
  questionId: number
  optionText: string
}

/** One question to answer or to read; `isRemoved` marks a question the Admin removed after it was answered. */
export interface AnswerQuestion {
  questionId: number
  questionText: string
  questionType: number
  isRemoved: boolean
  options: AnswerOption[]
}

/** One saved answer: the text of a Textbox question, or the chosen options of a choice question. */
export interface GivenAnswer {
  questionId: number
  answerText: string | null
  optionIds: number[]
}

/** A survey to answer (`SurveyAnswer/GetForEvent`) or answered (`SurveyAnswer/GetMyAnswers`, with `answers`). */
export interface SurveyToAnswer extends SurveyCardBase {
  questions: AnswerQuestion[]
  answers: GivenAnswer[]
}

/** One answered survey of the donor (`SurveyAnswer/GetMine`). */
export type AnsweredSurvey = SurveyCardBase

/** One answered question of a `SurveyAnswer/Save` body (the text for a Textbox, the options for a choice). */
export interface SurveyAnswerItem {
  questionId: number
  answerText?: string
  optionIds?: number[]
}

/** The body of `SurveyAnswer/Save`: only the answered questions. */
export interface SurveyAnswerSaveInput {
  surveyId: number
  eventId: number
  answers: SurveyAnswerItem[]
}

/** The survey and event of a donor's answers (`SurveyAnswer/GetMyAnswers`). */
export interface SurveyEventKey {
  surveyId: number
  eventId: number
}

//#endregion

//#region Route state

/** `location.state` of `/survey-editor`: the survey to edit, none to create. */
export interface SurveyEditorState {
  surveyId?: number
}

/** `location.state` of `/survey-response`: the survey and event, and whether the page only shows the donor's answers. */
export interface SurveyResponseState extends SurveyEventKey {
  readOnly: boolean
}

//#endregion

//#region Form values

/** One option of the editor. */
export interface SurveyOptionFormValues {
  optionText: string
}

/** One question of the editor: `rowKey` is the stable key of the row (`Question12` saved, `New1` added), used for the row and control ids. */
export interface SurveyQuestionFormValues {
  rowKey: string
  questionId: number
  hasAnswers: boolean
  questionText: string
  /** The type id as the select holds it. */
  questionType: string
  /** Always at least two slots, so a switch to a choice type shows the two required inputs; a Textbox sends none. */
  options: SurveyOptionFormValues[]
}

/** The values of the survey editor. */
export interface SurveyFormValues {
  surveyTitle: string
  /** The event id as the select holds it (`''` = none; the default survey has none). */
  eventId: string
  questions: SurveyQuestionFormValues[]
}

/** One question of the answer form: the text, the chosen option of a single choice and the chosen options of a multiple choice. */
export interface SurveyAnswerFormLine {
  questionId: number
  questionType: number
  answerText: string
  optionId: string
  optionIds: string[]
}

/** The values of the answer form. */
export interface SurveyAnswerFormValues {
  answers: SurveyAnswerFormLine[]
}

/** The paged query of the Admin survey list (`sortBy` `title` / `event` / `created`). */
export type SurveyListQuery = PageQuery

//#endregion

//#region Reports (Admin; phase 5 slice C)

/** One survey of the report's Survey Name select (`SurveyReport/GetSurveys`): the Admin's event surveys and the default survey. */
export interface ReportSurvey {
  surveyId: number
  surveyTitle: string
  isDefault: boolean
}

/** One event that answered the survey (the Event filter of the report). */
export interface ReportEvent {
  eventId: number
  eventName: string
}

/** One option of a question in the report: how many answered it and its share of the question's answers (rounded to 2 decimals). */
export interface ReportOption {
  optionId: number
  questionId: number
  optionText: string
  answeredCount: number
  percentage: number
}

/** One question in the report (1 Textbox, 2 Single Choice, 3 Multiple Choice); `isRemoved` marks a question removed after it was answered. */
export interface ReportQuestion {
  questionId: number
  questionText: string
  questionType: number
  isRemoved: boolean
  answeredCount: number
  options: ReportOption[]
}

/** The summary of a survey (`SurveyReport/GetSummary`): its events and its questions with the counts. */
export interface SurveyReportSummary {
  surveyId: number
  surveyTitle: string
  events: ReportEvent[]
  questions: ReportQuestion[]
}

/** The filters of `SurveyReport/GetSummary` and `SurveyReport/Export` (`eventId` and `questionId` optional: all when left out). */
export interface SurveyReportFilter {
  surveyId: number
  eventId?: number
  questionId?: number
}

/** One answer of a respondent: the text of a Textbox question, or the chosen options of a choice question. */
export interface RespondentAnswer {
  questionId: number
  answerText: string | null
  optionIds: number[]
}

/** One respondent (`SurveyReport/GetRespondents`): one row per donor and event. */
export interface SurveyRespondent {
  donorId: number
  donorName: string
  eventId: number
  eventName: string
  answers: RespondentAnswer[]
}

/** The query of `SurveyReport/GetRespondents`: the filters, an option only with a question, and the page (`sortBy` `name` / `event`; search a name prefix). */
export interface SurveyRespondentQuery extends PageQuery {
  surveyId: number
  eventId?: number
  questionId?: number
  optionId?: number
}

/** `location.state` of `/survey-answers`: the survey, and the event for the default survey. */
export interface SurveyAnswersState {
  surveyId: number
  eventId?: number
}

//#endregion

//#region Sharing (Admin; the landing anonymous, then Donor)

/** One donor of the Send Survey picker (`SurveyShare/GetDonors`): a member of the organisation not yet sent the survey. */
export interface ShareDonor {
  donorId: number
  donorName: string
}

/** One group of the Send Survey picker (`SurveyShare/GetGroups`). */
export interface ShareGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** The query of the two pickers: the survey and the page (search). */
export interface SurveySharePickerQuery extends PageQuery {
  surveyId: number
}

/** The body of `SurveyShare/Share`: at least one donor or group. */
export interface SurveyShareInput {
  surveyId: number
  donorIds: number[]
  groupIds: number[]
}

/** The answer of `SurveyShare/Share`. */
export interface SurveyShared {
  outcome: number
  recipientCount: number
}

/** The body of `SurveyShare/Resolve` and `SurveyShare/Open` (in the body, so the token never sits in an API address or a log). */
export interface SurveyTokenInput {
  token: string
}

/** The answer of `SurveyShare/Resolve`: only the names, nothing else before sign-in. */
export interface SharedSurveySummary {
  surveyTitle: string
  organizationName: string
}

/** The answer of `SurveyShare/Open`: the survey and the event to answer. */
export type SharedSurveyOpened = SurveyEventKey

/** What the sign-in and sign-up pages receive in `location.state`: the survey link to come back to. */
export interface SurveyLinkReturnState {
  from: string
}

//#endregion
