import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AISecurityListQuery, AISecurityReviewInput, AISecurityRow, AISecuritySummary, AISecuritySummaryQuery } from '../types/AISecurity.types'

const securityRoute = (action: string) => apiPath('aiAssistant', 'AISecurity', action)

/**
 * The blocked requests of the AI Security screen (AI Assistant API, `AISecurityController`, staff only): the list is paged, sorted, searched and filtered on the server (rule F-14), the summary
 * counts the same date range and portal, and a request can be marked reviewed or reopened. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiSecurityService = {
  list: async (query: AISecurityListQuery): Promise<ApiResult<PagedResult<AISecurityRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AISecurityRow>>>(securityRoute('GetAISecurityEventList'), { params: query })),

  summary: async (query: AISecuritySummaryQuery): Promise<ApiResult<AISecuritySummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AISecuritySummary>>(securityRoute('GetAISecuritySummary'), { params: query })),

  /** Marks a blocked request reviewed, or reopens it, with an optional note. */
  review: async (input: AISecurityReviewInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(securityRoute('ReviewAISecurityEvent'), input)),
}
