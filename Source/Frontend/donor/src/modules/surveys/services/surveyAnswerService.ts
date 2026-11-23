import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AnsweredSurvey, SurveyAnswerSaveInput, SurveyEventKey, SurveyToAnswer } from '../types/Survey.types'

const route = (action: string) => apiPath('donor', 'SurveyAnswer', action)

/**
 * The answering calls of the Donor API (`SurveyAnswerController`, Donor, phase 5 slice B): the survey an event offers, saving the answers, the
 * donor's answered surveys and his answers of one. The donor is always the token's user. Every method returns an `ApiResult` with the API's
 * message (rule F-11).
 */
export const surveyAnswerService = {
  /** The survey an event offers the caller, or `null` when it offers none (or he answered it). */
  forEvent: async (eventId: number): Promise<ApiResult<SurveyToAnswer | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyToAnswer | null>>(route('GetForEvent'), { params: { eventId } })),

  /** Saves the answered questions ("Saved Successfully."; 409 when already answered). */
  save: async (input: SurveyAnswerSaveInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(route('Save'), input)),

  /** One page of the surveys the caller answered (`sortBy` `event` / `title`; search the title). */
  mine: async (query: PageQuery): Promise<ApiResult<PagedResult<AnsweredSurvey>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AnsweredSurvey>>>(route('GetMine'), { params: query })),

  /** The caller's answers of one survey and event, removed questions marked. */
  myAnswers: async (key: SurveyEventKey): Promise<ApiResult<SurveyToAnswer>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyToAnswer>>(route('GetMyAnswers'), { params: key })),
}
