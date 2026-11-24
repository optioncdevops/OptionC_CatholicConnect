import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { participantHttp } from '@modules/participant-session'
import type { MySurvey, MySurveyList, SurveyAnswersInput } from '../types/ParticipantSurvey.types'

const route = (action: string) => apiPath('event', 'ParticipantSurvey', action)

/**
 * The surveys of a Confirmed booking of the signed-in participant (Event API, `ParticipantSurveyController`, the Participant token). The booking
 * and the survey travel in the query string and the answers are JSON; the participant is never sent. Every method returns an `ApiResult` with the
 * API's message (rule F-11), except `image`, the file.
 */
export const participantSurveyService = {
  /** The Published surveys of the booking's event (and the default surveys of its parish) with whether the participant answered each. */
  list: async (bookingId: number): Promise<ApiResult<MySurveyList>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<MySurveyList>>(route('GetMySurveys'), { params: { bookingId } })),

  /** One survey with its questions and, once answered, the participant's own answers. */
  get: async (bookingId: number, surveyId: number): Promise<ApiResult<MySurvey>> =>
    unwrapEnvelope(await participantHttp.get<ApiResponse<MySurvey>>(route('GetMySurvey'), { params: { bookingId, surveyId } })),

  /** Saves the answers (201); a second answer is a 409, a Closed or Draft survey a 409. */
  save: async (bookingId: number, surveyId: number, input: SurveyAnswersInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await participantHttp.post<ApiResponse<null>>(route('SaveMySurvey'), input, { params: { bookingId, surveyId } })),

  /** The cover image of a survey as an image file (it needs the bearer token, so it is fetched as a blob). */
  image: async (bookingId: number, surveyId: number): Promise<Blob> =>
    await participantHttp.get<Blob>(route('GetMySurveyImage'), { params: { bookingId, surveyId }, responseType: 'blob' }),
}
