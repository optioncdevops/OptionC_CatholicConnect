import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  SurveyAttendeePickPage,
  SurveyAttendeePickQuery,
  SurveyEdit,
  SurveyEventPick,
  SurveyEventPickQuery,
  SurveyInput,
  SurveyQuery,
  SurveyReport,
  SurveyPending,
  SurveyRespondent,
  SurveyRow,
  SurveyScopeQuery,
  SurveyShareInput,
  SurveyShareResult,
  SurveyTextAnswer,
  SurveyTextAnswerQuery,
} from '../types/Survey.types'

const route = (action: string) => apiPath('event', 'Survey', action)

/**
 * Surveys (Event API, `SurveyController`, feature 40): the surveys of the signed-in user's parish. Ids, the event and the status travel in the
 * query string, a save is JSON, the cover image is multipart (part `file`); the parish and the user are never sent. Every list is paged,
 * sorted and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except `image`, the file.
 */
export const surveyService = {
  list: async (query: SurveyQuery): Promise<ApiResult<PagedResult<SurveyRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyRow>>>(route('GetSurveys'), { params: query })),

  /** One survey with its questions and the events of the parish; `id` 0 gives the blank add form. */
  get: async (id: number): Promise<ApiResult<SurveyEdit>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyEdit>>(route('GetSurveyById'), { params: { id } })),

  /** The results of a survey: the counts per question and option; `eventId` narrows a default survey to one event. */
  results: async (id: number, eventId: number | undefined): Promise<ApiResult<SurveyReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyReport>>(route('GetSurveyResults'), { params: { id, eventId } })),

  /** One page of the text answers of a question, newest first. */
  textAnswers: async (query: SurveyTextAnswerQuery): Promise<ApiResult<PagedResult<SurveyTextAnswer>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyTextAnswer>>>(route('GetSurveyTextAnswers'), { params: query })),

  /** One page of the respondents of a survey. */
  respondents: async (query: SurveyScopeQuery): Promise<ApiResult<PagedResult<SurveyRespondent>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyRespondent>>>(route('GetSurveyRespondents'), { params: query })),

  /** One page of the attendees who were sent a survey and have not answered it. */
  pending: async (query: SurveyScopeQuery): Promise<ApiResult<PagedResult<SurveyPending>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyPending>>>(route('GetSurveyPending'), { params: query })),

  /** Adds a survey (201); the answer's data is the new survey id. */
  create: async (input: SurveyInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSurvey'), input)),

  update: async (id: number, input: SurveyInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSurvey'), input, { params: { id } })),

  /** Sets the status of a survey (1 Draft, 2 Published, 3 Closed); the id and the status travel in the query string. */
  setStatus: async (id: number, status: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetSurveyStatus'), undefined, { params: { id, status } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSurvey'), { params: { id } })),

  /** Deletes one question of a saved survey that has no answers (the API renumbers the others). */
  removeQuestion: async (id: number, questionId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSurveyQuestion'), { params: { id, questionId } })),

  /** Uploads the cover image of a survey (PNG or JPEG, at most 1 MB; it replaces the stored one), the part name is `file`. */
  uploadImage: async (id: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('UploadSurveyImage'), toFormData({ file }), { params: { id } })),

  /** Removes the cover image of a survey. */
  removeImage: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSurveyImage'), { params: { id } })),

  /** The cover image of a survey as an image file (it needs the bearer token, so it is fetched as a blob). */
  image: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetSurveyImage'), { params: { id }, responseType: 'blob' }),

  /** Records the share of a published survey with attendees of an event (the mail is off: the invitations are recorded as Not Sent). */
  share: async (id: number, eventId: number, input: SurveyShareInput): Promise<ApiResult<SurveyShareResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SurveyShareResult>>(route('ShareSurvey'), input, { params: { id, eventId } })),

  /** One page of the events of the parish for the event pickers (`Event/GetEvents`). */
  events: async (query: SurveyEventPickQuery): Promise<ApiResult<PagedResult<SurveyEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),

  /** One page of the attendees of an event for the share dialog (`Attendee/GetAttendees`, which needs the Attendees right). */
  attendees: async (query: SurveyAttendeePickQuery): Promise<ApiResult<SurveyAttendeePickPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyAttendeePickPage>>(apiPath('event', 'Attendee', 'GetAttendees'), { params: query })),
}
