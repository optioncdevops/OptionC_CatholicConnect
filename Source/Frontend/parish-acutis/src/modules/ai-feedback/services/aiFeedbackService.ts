import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AIFeedbackListQuery, AIFeedbackQuestionListQuery, AIFeedbackQuestionRow, AIFeedbackRow, AIFeedbackSummary, AIFeedbackSummaryQuery } from '../types/AIFeedback.types'

const feedbackRoute = (action: string) => apiPath('aiAssistant', 'AIFeedback', action)

/**
 * The feedback of the AI Feedback screen (AI Assistant API, `AIFeedbackController`, staff only): the thumbs up and down of the chat users and how they feed the learned FAQ. The lists are paged,
 * sorted, searched and filtered on the server (rule F-14); dates travel in the query string (`yyyy-MM-dd`). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiFeedbackService = {
  /** The figures of the date range, customer type and portal. */
  summary: async (query: AIFeedbackSummaryQuery): Promise<ApiResult<AIFeedbackSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIFeedbackSummary>>(feedbackRoute('GetAIFeedbackSummary'), { params: query })),

  /** One page of the ratings (no question or answer text). */
  list: async (query: AIFeedbackListQuery): Promise<ApiResult<PagedResult<AIFeedbackRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIFeedbackRow>>>(feedbackRoute('GetAIFeedbackList'), { params: query })),

  /** One page of the questions with their thumbs up and down and whether they were learned. */
  questions: async (query: AIFeedbackQuestionListQuery): Promise<ApiResult<PagedResult<AIFeedbackQuestionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIFeedbackQuestionRow>>>(feedbackRoute('GetAIFeedbackQuestionList'), { params: query })),
}
