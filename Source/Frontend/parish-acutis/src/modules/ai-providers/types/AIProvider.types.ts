/** The kind of provider as the API stores it: 1 Anthropic, 2 OpenAI, 3 Gemini, 4 an OpenAI-compatible service. */
export type AIProviderKind = 1 | 2 | 3 | 4

/** Whether the model passed the tool-chat evaluation: 0 untested, 1 passed, 2 failed (set by the evaluation, never edited here). */
export type AIToolChatStatus = 0 | 1 | 2

/** A provider of the catalog (`AIProvider/GetAIProviderCatalogList`). `updatedAt` is a UTC time without `Z`. */
export interface AIProviderRow {
  id: number
  code: string
  name: string
  kind: AIProviderKind
  baseUrl: string | null
  hasAdapter: boolean
  isActive: boolean
  modelCount: number
  activeModelCount: number
  updatedAt: string | null
}

/** The values of the provider form. */
export interface AIProviderFormValues {
  name: string
  baseUrl: string
  isActive: boolean
}

/** The values of the add provider form (an OpenAI-compatible provider: the kind is fixed by the API). */
export interface AIProviderAddFormValues {
  name: string
  code: string
  baseUrl: string
}

/** The body of the provider add (`AIProvider/AddAIProvider`): only an OpenAI-compatible provider can be added; the code never changes afterwards. */
export interface AIProviderAddInput {
  name: string
  code: string
  baseUrl: string
}

/** The body of the provider update (`AIProvider/UpdateAIProvider`): the code and kind cannot be changed. */
export interface AIProviderUpdateInput {
  id: number
  name: string
  baseUrl: string | null
  isActive: boolean
}

/** The size of a model as the API stores it: 1 Small, 2 Medium, 3 Large (a model that is not classified has none). */
export type AIModelSizeTier = 1 | 2 | 3

/** A model (`AIProvider/GetAIModelList`). `updatedAt` is a UTC time without `Z`. */
export interface AIModelRow {
  id: number
  providerId: number
  providerName: string
  modelCode: string
  displayName: string
  supportsTools: boolean
  supportsStreaming: boolean
  supportsCaching: boolean
  supportsThinking: boolean
  contextWindow: number | null
  maxOutputTokens: number | null
  toolChatStatus: AIToolChatStatus
  sizeTier: AIModelSizeTier | null
  isActive: boolean
  updatedAt: string | null
}

/** The values of the model form. The token limits are text (the form keeps what is typed); the code is typed on an add and fixed afterwards. */
export interface AIModelFormValues {
  providerId: string
  modelCode: string
  displayName: string
  supportsTools: boolean
  supportsStreaming: boolean
  supportsCaching: boolean
  supportsThinking: boolean
  contextWindow: string
  maxOutputTokens: string
  /** The size as text: `'0'` none, `'1'` Small, `'2'` Medium, `'3'` Large. */
  sizeTier: string
  isActive: boolean
}

/** The fields an add and an update of a model share (`AIModelBaseDTO`). */
export interface AIModelSettingsInput {
  displayName: string
  supportsTools: boolean
  supportsStreaming: boolean
  supportsCaching: boolean
  supportsThinking: boolean
  contextWindow: number | null
  maxOutputTokens: number | null
  /** On an update, null clears the size. */
  sizeTier: AIModelSizeTier | null
  isActive: boolean
}

/** The body of a model add (`AIProvider/SaveAIModel`). */
export interface AIModelCreateInput extends AIModelSettingsInput {
  providerId: number
  modelCode: string
}

/** The body of a model update (`AIProvider/UpdateAIModel`): the code cannot be changed. */
export interface AIModelUpdateInput extends AIModelSettingsInput {
  id: number
}

/** A token weight (`AIProvider/GetAITokenWeightList`): the default row has no model, a model row overrides it. `updatedAt` is a UTC time without `Z`. */
export interface AITokenWeightRow {
  id: number
  modelId: number | null
  modelCode: string | null
  modelName: string | null
  providerName: string | null
  inputWeight: number
  outputWeight: number
  cacheWriteWeight: number
  cacheReadWeight: number
  updatedAt: string
}

/** The values of the weight form: the weights are text (the form keeps what is typed, so the decimals are checked exactly); the model is chosen on an add. */
export interface AITokenWeightFormValues {
  modelId: string
  inputWeight: string
  outputWeight: string
  cacheWriteWeight: string
  cacheReadWeight: string
}

/** The body of a weight save (`AIProvider/UpdateAITokenWeight`): `modelId` is null for the default row. */
export interface AITokenWeightInput {
  modelId: number | null
  inputWeight: number
  outputWeight: number
  cacheWriteWeight: number
  cacheReadWeight: number
}
