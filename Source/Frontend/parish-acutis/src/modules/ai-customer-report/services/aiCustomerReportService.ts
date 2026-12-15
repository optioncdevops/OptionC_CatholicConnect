import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AICustomerReportPage, AICustomerReportQuery } from '../types/AICustomerReport.types'

const reportRoute = (action: string) => apiPath('aiAssistant', 'AICustomerReport', action)

/**
 * The customer report of the AI Customer Report screen (AI Assistant API, `AICustomerReportController`, staff only): one row per diocese and parish customer, paged, sorted, searched and filtered on
 * the server (rule F-14), with the totals of the whole report; dates travel in the query string (`yyyy-MM-dd`). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiCustomerReportService = {
  /** One page of the customer report with the totals of the whole report. */
  report: async (query: AICustomerReportQuery): Promise<ApiResult<AICustomerReportPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AICustomerReportPage>>(reportRoute('GetAICustomerReport'), { params: query })),
}
