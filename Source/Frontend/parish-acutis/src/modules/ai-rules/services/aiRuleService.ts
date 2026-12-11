import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AIRule, AIRuleCreateInput, AIRuleHistoryQuery, AIRuleHistoryRow, AIRuleListQuery, AIRuleRow, AIRuleStatusInput, AIRulesPack, AIRulesPackQuery, AIRuleUpdateInput } from '../types/AIRule.types'

const ruleRoute = (action: string) => apiPath('aiAssistant', 'AIRule', action)

/**
 * The guardrail rules of the AI Rules screen (AI Assistant API, `AIRuleController`, staff only): the list and the history are paged, sorted and searched on the server (rule F-14), an id travels in
 * the query string, a save is JSON. There is no delete. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiRuleService = {
  list: async (query: AIRuleListQuery): Promise<ApiResult<PagedResult<AIRuleRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIRuleRow>>>(ruleRoute('GetAIRuleList'), { params: query })),

  get: async (id: number): Promise<ApiResult<AIRule>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIRule>>(ruleRoute('GetAIRuleById'), { params: { id } })),

  history: async (query: AIRuleHistoryQuery): Promise<ApiResult<PagedResult<AIRuleHistoryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIRuleHistoryRow>>>(ruleRoute('GetAIRuleHistoryList'), { params: query })),

  /** The exact rules pack the chat reads, with its size. */
  pack: async (query: AIRulesPackQuery): Promise<ApiResult<AIRulesPack>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIRulesPack>>(ruleRoute('GetAIRulesPack'), { params: query })),

  /** Adds a staff rule; the answer's data is the new rule id. */
  create: async (input: AIRuleCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(ruleRoute('SaveAIRule'), input)),

  update: async (input: AIRuleUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(ruleRoute('UpdateAIRule'), input)),

  /** Activates or deactivates a rule. */
  updateStatus: async (input: AIRuleStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(ruleRoute('UpdateAIRuleStatus'), input)),
}
