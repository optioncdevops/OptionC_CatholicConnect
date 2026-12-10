import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { ApiError, httpClient } from '@app/config/httpClient'
import type {
  AIKeyAccountChoiceQuery, AIKeyAccountOption, AIKeyListQuery, AIKeyProviderOption, AIKeyRow, AIKeyStatusInput, AIKeyTestInput, AIKeyTestResult, AIKeyUpdateInput, AIPlatformKeyInput, AIProviderModelOption,
} from '../types/AIKey.types'

const keyRoute = (action: string) => apiPath('aiAssistant', 'AICustomerKey', action)

/**
 * The AI keys of the AI Keys screen (AI Assistant API, `AICustomerKeyController`, staff only): the list is paged, sorted, searched and filtered on the server (rule F-14), a status change is
 * JSON. A key value is never read: a row holds only its last four characters. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiKeyService = {
  list: async (query: AIKeyListQuery): Promise<ApiResult<PagedResult<AIKeyRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIKeyRow>>>(keyRoute('GetAIKeyList'), { params: query })),

  /** The models of one provider (active and inactive; the key dialogs offer the active ones), for the Models select of the key dialogs. */
  providerModels: async (providerId: number): Promise<ApiResult<AIProviderModelOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIProviderModelOption[]>>(apiPath('aiAssistant', 'AIProvider', 'GetAIModelList'), { params: { providerId } })),

  /** Adds a platform key with its token limit and models (write-only: the API encrypts it and never returns it); the answer's data is the new key id. */
  addPlatformKey: async (input: AIPlatformKeyInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(keyRoute('AddAIPlatformKey'), input)),

  /** Replaces the token limit and the models of a key (a null or 0 limit removes the limit; no model and no new model codes means every model of the provider). */
  updateKey: async (input: AIKeyUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(keyRoute('UpdateAIKey'), input)),

  /** Activates or disables a key. */
  updateStatus: async (input: AIKeyStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(keyRoute('UpdateAIKeyStatus'), input)),

  /**
   * Tests a key with a minimal request to its provider. A key the provider refused (422) or a provider that is busy (503) still answers with the test result in the body, so the
   * result is returned with the HTTP status and the API's message (the page shows the message and the result); any other failure is thrown.
   */
  testKey: async (input: AIKeyTestInput): Promise<ApiResult<AIKeyTestResult>> => {
    try {
      return unwrapEnvelope(await httpClient.post<ApiResponse<AIKeyTestResult>>(keyRoute('TestAIKey'), input))
    } catch (e) {
      const body = e instanceof ApiError ? (e.body as Partial<ApiResponse<AIKeyTestResult>> | undefined) : undefined
      if (e instanceof ApiError && body?.resultData && body.statusMessage) return { data: body.resultData, statusCode: e.status, statusMessage: body.statusMessage }
      throw e
    }
  },

  /** The active AI providers of the provider filter. */
  providers: async (): Promise<ApiResult<AIKeyProviderOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIKeyProviderOption[]>>(keyRoute('GetAIProviderList'))),

  /** One page of the AI customers that match the typed text, for the customer filter. */
  accounts: async (query: AIKeyAccountChoiceQuery): Promise<ApiResult<PagedResult<AIKeyAccountOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIKeyAccountOption>>>(apiPath('aiAssistant', 'AICustomer', 'GetAICustomerList'), { params: query })),
}
