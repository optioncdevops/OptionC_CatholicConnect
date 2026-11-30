import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { OpenSurvey, OpenSurveyQuery, SurveyFormData, SurveyResponseInput } from '../types/SurveyForm.types'

const route = (action: string) => apiPath('parish', 'SurveyResponse', action)

/**
 * Survey Form (Parish API, `SurveyResponseController`, feature 90; reading is enough to answer): the open surveys of the parish, the form of one and the
 * caller's answers, once per survey. The person answering is the token's and is never sent. Every method returns an `ApiResult` with the API's message (F-11).
 */
export const surveyFormService = {
  list: async (query: OpenSurveyQuery): Promise<ApiResult<PagedResult<OpenSurvey>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OpenSurvey>>>(route('GetOpenSurveys'), { params: query })),

  /** The form of one open survey, with whether the caller answered it. */
  form: async (surveyId: number): Promise<ApiResult<SurveyFormData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyFormData>>(route('GetSurveyForm'), { params: { surveyId } })),

  /** Sends the answers; the answer's data is the new response id (201). */
  save: async (input: SurveyResponseInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSurveyResponse'), input)),
}
