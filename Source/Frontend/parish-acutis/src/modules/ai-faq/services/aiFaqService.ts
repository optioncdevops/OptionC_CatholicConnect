import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  AIFaq, AIFaqCreateInput, AIFaqListQuery, AIFaqRow, AIFaqStatusInput, AIFaqUpdateInput, AIQuestion, AIQuestionDismissInput, AIQuestionIdInput, AIQuestionListQuery, AIQuestionRow,
} from '../types/AIFaq.types'

const faqRoute = (action: string) => apiPath('aiAssistant', 'AIFaq', action)
const questionRoute = (action: string) => apiPath('aiAssistant', 'AIQuestion', action)

/**
 * The FAQ answer store of the AI FAQ screens (AI Assistant API, `AIFaqController`, staff only): the list is paged, sorted, searched and filtered on the server (rule F-14), an id travels in the query
 * string, a save is JSON. There is no delete: an entry is retired. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiFaqService = {
  list: async (query: AIFaqListQuery): Promise<ApiResult<PagedResult<AIFaqRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIFaqRow>>>(faqRoute('GetAIFaqList'), { params: query })),

  get: async (id: number): Promise<ApiResult<AIFaq>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIFaq>>(faqRoute('GetAIFaqById'), { params: { id } })),

  /** Adds an entry as a Draft; the answer's data is the new entry id. */
  create: async (input: AIFaqCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(faqRoute('AddAIFaq'), input)),

  /** Changes an entry; its phrasings are replaced. */
  update: async (input: AIFaqUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(faqRoute('UpdateAIFaq'), input)),

  /** Activates, retires or sets back to Draft. */
  updateStatus: async (input: AIFaqStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(faqRoute('UpdateAIFaqStatus'), input)),
}

/**
 * The most asked questions of the Top Questions screen (AI Assistant API, `AIQuestionController`, staff only): the list is paged and sorted on the server, a question can be made a FAQ entry or
 * dismissed (and restored). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiQuestionService = {
  list: async (query: AIQuestionListQuery): Promise<ApiResult<PagedResult<AIQuestionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIQuestionRow>>>(questionRoute('GetAIQuestionList'), { params: query })),

  /** One question with its sample answer. */
  get: async (id: number): Promise<ApiResult<AIQuestion>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIQuestion>>(questionRoute('GetAIQuestionById'), { params: { id } })),

  /** Makes a Draft FAQ entry from the question; the answer's data is the new FAQ entry id. */
  promote: async (input: AIQuestionIdInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(questionRoute('PromoteAIQuestion'), input)),

  /** Hides a question from the list, or shows it again. */
  dismiss: async (input: AIQuestionDismissInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(questionRoute('DismissAIQuestion'), input)),
}
