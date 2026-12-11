import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  AIModelCreateInput, AIModelRow, AIModelUpdateInput, AIProviderAddInput, AIProviderRow, AIProviderUpdateInput, AITokenWeightInput, AITokenWeightRow,
} from '../types/AIProvider.types'

const providerRoute = (action: string) => apiPath('aiAssistant', 'AIProvider', action)

/**
 * The providers, models and token weights of the AI Providers & Models screen (AI Assistant API, `AIProviderController`, staff only). The lists are short and bounded (a handful of
 * providers, tens of models), so they are read whole and shown by the client table. Every method
 * returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiProviderService = {
  providers: async (): Promise<ApiResult<AIProviderRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIProviderRow[]>>(providerRoute('GetAIProviderCatalogList'))),

  /** Adds an OpenAI-compatible provider (xAI Grok, Groq and the like); the answer's data is the new provider id. */
  addProvider: async (input: AIProviderAddInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(providerRoute('AddAIProvider'), input)),

  /** Changes the name, the base URL and the active flag of a provider. */
  updateProvider: async (input: AIProviderUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(providerRoute('UpdateAIProvider'), input)),

  /** The models of one provider, or of every provider when `providerId` is not given. */
  models: async (providerId?: number): Promise<ApiResult<AIModelRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AIModelRow[]>>(providerRoute('GetAIModelList'), { params: { providerId } })),

  /** Adds a model to a provider; the answer's data is the new model id. */
  createModel: async (input: AIModelCreateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(providerRoute('SaveAIModel'), input)),

  /** Changes a model (its code cannot change). */
  updateModel: async (input: AIModelUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(providerRoute('UpdateAIModel'), input)),

  /** The default token weights and the weights of the models that have their own. */
  weights: async (): Promise<ApiResult<AITokenWeightRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AITokenWeightRow[]>>(providerRoute('GetAITokenWeightList'))),

  /** Saves the weights of one model, or the default weights when `modelId` is null. */
  saveWeight: async (input: AITokenWeightInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(providerRoute('UpdateAITokenWeight'), input)),
}
