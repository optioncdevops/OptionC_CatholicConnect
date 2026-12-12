import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { ApiError, httpClient } from '@app/config/httpClient'
import type {
  AICustomerCreateInput, AICustomerDetail, AICustomerKey, AICustomerKeyInput, AICustomerKeySaveResult, AICustomerKeyStatusInput, AICustomerKeyTestInput, AICustomerKeyTestResult, AICustomerKeyUpdateInput, AICustomerListQuery,
  AICustomerPlatformKeyInput, AICustomerPlatformKeyUpdateInput, AICustomerSummary, AICustomerUpdateInput, AICustomerUser, AICustomerUserQuery, AICustomerUserSetInput, AICustomerTestMessageInput,
  AICustomerTestMessageResult, AIDioceseOption, AIDioceseOptions, AIModelOption, AIModelOptionQuery, AIParishChoiceQuery, AIParishOption, AIPlatformKeyOption, AIProviderModelOption, AIProviderOption,
} from '../types/AICustomer.types'

const customerRoute = (action: string) => apiPath('aiAssistant', 'AICustomer', action)
const userRoute = (action: string) => apiPath('aiAssistant', 'AICustomerUser', action)
const keyRoute = (action: string) => apiPath('aiAssistant', 'AICustomerKey', action)
const providerRoute = (action: string) => apiPath('aiAssistant', 'AIProvider', action)

/**
 * The AI customers of the Acutis portal (AI Assistant API, `AICustomerController`, `AICustomerUserController` and `AICustomerKeyController`): the list and the candidate users are paged, sorted
 * and searched on the server (rule F-14), ids travel in the query string, a save is JSON. The API key is write-only: it is sent by `saveKey` and never read back (a key row holds only its last four
 * characters); a customer's keys are listed, added, linked, enabled and tested by their own calls, not by the customer save. Every method returns an `ApiResult` with the API's message (rule F-11). The diocese and parish option lists read the Parish API of the same portal (`parishAcutis`).
 */
export const aiCustomerService = {
  list: async (query: AICustomerListQuery): Promise<ApiResult<PagedResult<AICustomerSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AICustomerSummary>>>(customerRoute('GetAICustomerList'), { params: query })),

  get: async (id: number): Promise<ApiResult<AICustomerDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AICustomerDetail>>(customerRoute('GetAICustomerById'), { params: { id } })),

  /** Adds an AI customer; the answer's data is the new account id. */
  create: async (input: AICustomerCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(customerRoute('SaveAICustomer'), input)),

  update: async (input: AICustomerUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(customerRoute('UpdateAICustomer'), input)),

  /** The active models of several providers (keys not saved yet) or of the providers of a customer's usable keys, for the Models select of the form. */
  modelOptions: async (query: AIModelOptionQuery): Promise<ApiResult<AIModelOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIModelOption[]>>(customerRoute('GetAIAccountModelOptionList'), { params: query })),

  /** The keys of a customer (its own keys, history included, and the platform keys linked to it): a short list, not paged. */
  accountKeys: async (accountId: number): Promise<ApiResult<AICustomerKey[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AICustomerKey[]>>(customerRoute('GetAIAccountKeyList'), { params: { accountId } })),

  /** The active AI providers of the key and consent selects. */
  providers: async (): Promise<ApiResult<AIProviderOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIProviderOption[]>>(keyRoute('GetAIProviderList'))),

  /** The platform keys a customer may be pointed at (may be empty). */
  platformKeys: async (): Promise<ApiResult<AIPlatformKeyOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIPlatformKeyOption[]>>(keyRoute('GetAIPlatformKeyList'))),

  /** The models of one provider (active and inactive; the key dialogs offer the active ones), for the Models select of the key dialogs. */
  providerModels: async (providerId: number): Promise<ApiResult<AIProviderModelOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIProviderModelOption[]>>(providerRoute('GetAIModelList'), { params: { providerId } })),

  /** Adds an own key of the customer with its token limit and models (write-only: it is encrypted by the API and never returned); the answer's data holds the new key id and the key it replaced. */
  saveKey: async (input: AICustomerKeyInput): Promise<ApiResult<AICustomerKeySaveResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<AICustomerKeySaveResult>>(keyRoute('SaveAICustomerKey'), input)),

  /** Replaces the token limit and the models of a key (a null or 0 limit removes the limit; no model and no new model codes means every model of the provider). */
  updateKey: async (input: AICustomerKeyUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(keyRoute('UpdateAIKey'), input)),

  /** Links a platform key to the customer. */
  addPlatformKey: async (input: AICustomerPlatformKeyInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(customerRoute('AddAIAccountPlatformKey'), input)),

  /** Switches the link of a platform key on or off. */
  updatePlatformKey: async (input: AICustomerPlatformKeyUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(customerRoute('UpdateAIAccountPlatformKey'), input)),

  /** Enables or disables an own key. */
  updateKeyStatus: async (input: AICustomerKeyStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(keyRoute('UpdateAIKeyStatus'), input)),

  /**
   * Tests a key with a minimal request to its provider. A key the provider refused (422) or a provider that is busy (503) still answers with the test result in the body, so the
   * result is returned with the HTTP status and the API's message (the dialog shows both); any other failure is thrown.
   */
  testKey: async (input: AICustomerKeyTestInput): Promise<ApiResult<AICustomerKeyTestResult>> => {
    try {
      return unwrapEnvelope(await httpClient.post<ApiResponse<AICustomerKeyTestResult>>(keyRoute('TestAIKey'), input))
    } catch (e) {
      const body = e instanceof ApiError ? (e.body as Partial<ApiResponse<AICustomerKeyTestResult>> | undefined) : undefined
      if (e instanceof ApiError && body?.resultData && body.statusMessage) return { data: body.resultData, statusCode: e.status, statusMessage: body.statusMessage }
      throw e
    }
  },

  /** Sends one short test message through the key and provider of a customer (the call is recorded as usage of the account); the answer holds the reply and the token figures. */
  sendTestMessage: async (input: AICustomerTestMessageInput): Promise<ApiResult<AICustomerTestMessageResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<AICustomerTestMessageResult>>(customerRoute('SendAICustomerTestMessage'), input)),

  /** The candidate users of a customer (paged), each with the allowed flag. */
  users: async (query: AICustomerUserQuery): Promise<ApiResult<PagedResult<AICustomerUser>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AICustomerUser>>>(userRoute('GetAICustomerUserList'), { params: query })),

  /** Replaces the set of allowed users of a customer with `userIds`. */
  saveUsers: async (input: AICustomerUserSetInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(userRoute('SaveAICustomerUsers'), input)),

  /** The dioceses of the Add form (the Parish API's option list, the same one the parish filter uses). */
  dioceses: async (): Promise<ApiResult<AIDioceseOption[]>> => {
    const result = unwrapEnvelope(await httpClient.get<ApiResponse<AIDioceseOptions>>(apiPath('parishAcutis', 'Parish', 'GetParishOptions')))
    return { ...result, data: result.data.dioceses }
  },

  /** One page of the main parishes of a diocese that match the typed text (the Parish API's list). */
  parishes: async (query: AIParishChoiceQuery): Promise<ApiResult<PagedResult<AIParishOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AIParishOption>>>(apiPath('parishAcutis', 'Parish', 'GetParishes'), { params: query })),
}
