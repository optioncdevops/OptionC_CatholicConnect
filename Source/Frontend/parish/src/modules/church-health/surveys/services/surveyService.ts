import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  Survey,
  SurveyInput,
  SurveyQuery,
  SurveyQuestion,
  SurveyQuestionInput,
  SurveyQuestionRow,
  SurveyQuestionUpdateInput,
  SurveyResults,
  SurveyTextAnswer,
  SurveyTextAnswerQuery,
  SurveyUpdateInput,
} from '../types/Survey.types'

const route = (action: string) => apiPath('parish', 'Survey', action)

/**
 * Surveys (Parish API, `SurveyController`, feature 87): the surveys of the parish and their questions with the options of a choice question. The list is
 * paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult`
 * with the API's message (rule F-11).
 */
export const surveyService = {
  list: async (query: SurveyQuery): Promise<ApiResult<PagedResult<Survey>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Survey>>>(route('GetSurveys'), { params: query })),

  get: async (id: number): Promise<ApiResult<Survey>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Survey>>(route('GetSurvey'), { params: { id } })),

  /** Saves a new survey; the answer's data is the new id (201). */
  create: async (input: SurveyInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSurvey'), input)),

  update: async (input: SurveyUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSurvey'), input)),

  /** Deletes a survey together with its questions. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSurvey'), { params: { id } })),

  /** The live questions of one survey by order (a short list, unpaged). */
  questions: async (surveyId: number): Promise<ApiResult<SurveyQuestionRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyQuestionRow[]>>(route('GetSurveyQuestions'), { params: { surveyId } })),

  /** One question with its options. */
  question: async (id: number): Promise<ApiResult<SurveyQuestion>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyQuestion>>(route('GetSurveyQuestion'), { params: { id } })),

  /** Saves a new question; the answer's data is the new id (201). */
  createQuestion: async (input: SurveyQuestionInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSurveyQuestion'), input)),

  updateQuestion: async (input: SurveyQuestionUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSurveyQuestion'), input)),

  removeQuestion: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSurveyQuestion'), { params: { id } })),

  /** The results of one survey: the response count and the counts of each question and option. */
  results: async (surveyId: number): Promise<ApiResult<SurveyResults>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyResults>>(route('GetSurveyResults'), { params: { surveyId } })),

  /** One page of the text answers of one question, the latest first. */
  textAnswers: async (query: SurveyTextAnswerQuery): Promise<ApiResult<PagedResult<SurveyTextAnswer>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyTextAnswer>>>(route('GetSurveyTextAnswers'), { params: query })),
}
