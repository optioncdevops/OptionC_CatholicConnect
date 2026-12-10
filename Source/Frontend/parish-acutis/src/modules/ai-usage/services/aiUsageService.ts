import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AIAccountChoiceQuery, AIAccountOption, AIModelOption, AIUsageListQuery, AIUsageRow, AIUsageSummaryPage, AIUsageSummaryQuery } from '../types/AIUsage.types'

const usageRoute = (action: string) => apiPath('aiAssistant', 'AIUsage', action)

/**
 * The usage of the AI Usage screen (AI Assistant API, `AIUsageController`, staff only): the usage detail is paged, sorted and filtered on the server (rule F-14), the summary is paged with the
 * totals of the whole range, ids and dates travel in the query string (`yyyy-MM-dd`). Every method returns an `ApiResult` with the API's message (rule F-11). The select lists read the customer
 * and model lists of the same API.
 */
export const aiUsageService = {
  /** One page of the usage detail. */
  usage: async (query: AIUsageListQuery): Promise<ApiResult<PagedResult<AIUsageRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIUsageRow>>>(usageRoute('GetAIUsageList'), { params: query })),

  /** One page of the usage summary (one row per customer) with the totals of the whole range. */
  summary: async (query: AIUsageSummaryQuery): Promise<ApiResult<AIUsageSummaryPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIUsageSummaryPage>>(usageRoute('GetAIUsageSummary'), { params: query })),

  /** One page of the AI customers that match the typed text, for the account filter. */
  accounts: async (query: AIAccountChoiceQuery): Promise<ApiResult<PagedResult<AIAccountOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIAccountOption>>>(apiPath('aiAssistant', 'AICustomer', 'GetAICustomerList'), { params: query })),

  /** Every model with its provider, for the model filter. */
  models: async (): Promise<ApiResult<AIModelOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIModelOption[]>>(apiPath('aiAssistant', 'AIProvider', 'GetAIModelList'))),
}
