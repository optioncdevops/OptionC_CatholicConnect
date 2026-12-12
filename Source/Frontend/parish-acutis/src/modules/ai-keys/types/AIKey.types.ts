import type { PageQuery } from '@app/api/unwrapEnvelope'

/** Where a key comes from: 1 a platform key, 2 the own (client) key of a customer. */
export type AIKeySource = 1 | 2

/** The status of a key: 1 active, 2 invalid (the provider refused it), 3 disabled. */
export type AIKeyStatus = 1 | 2 | 3

/** The statuses a person may set (`AIKeyStatusDTO`): 1 active, 3 disabled. */
export type AIKeySettableStatus = 1 | 3

/** The query of the key list: the shared paging fields and the optional customer, provider, source and status filters (omitted = no filter). The search matches the key label and the customer name. */
export interface AIKeyListQuery extends PageQuery {
  accountId?: number
  providerId?: number
  source?: number
  status?: number
}

/** How the token limit of a key counts: 1 Total (one time), 2 Monthly (refilled each month). */
export type AIKeyLimitPeriod = 1 | 2

/** The size of a model as the API stores it: 1 Small, 2 Medium, 3 Large (a model that is not classified has none). */
export type AIKeyModelSize = 1 | 2 | 3

/** A model a key was bought for, as the key list carries it (`models` of a row); the list is empty when the key serves every model of its provider. */
export interface AIKeyModelRef {
  keyId: number
  modelId: number
  modelCode: string
  displayName: string
  sizeTier: AIKeyModelSize | null
}

/**
 * A row of the key list (`AICustomerKey/GetAIKeyList`); the key value is never in a row (only its last four characters). `tokenLimit` is null when the key has no limit; `tokensUsed` counts against the
 * limit in the current period (the total used when there is no limit); `tokensRemaining` is null when the key has no limit; `models` is empty when the key serves every model of its provider. Dates are UTC times
 * without `Z`.
 */
export interface AIKeyRow {
  id: number
  accountId: number | null
  accountName: string | null
  providerId: number
  providerName: string
  source: AIKeySource
  label: string
  last4: string | null
  status: AIKeyStatus
  lastValidatedOn: string | null
  expiresOn: string | null
  createdAt: string
  tokenLimit: number | null
  limitPeriod: AIKeyLimitPeriod | null
  tokensUsed: number
  tokensRemaining: number | null
  models: AIKeyModelRef[]
}

/** The body of the status change (`AICustomerKey/UpdateAIKeyStatus`). */
export interface AIKeyStatusInput {
  id: number
  status: AIKeySettableStatus
}

/** The body of the connection test (`AICustomerKey/TestAIKey`). */
export interface AIKeyTestInput {
  id: number
}

/** The outcome of a connection test (`AIKeyTestResult`); the answer carries it on 200 (accepted), 422 (refused) and 503 (provider busy). `status` is the status the key has now (1 active, 2 invalid, or the unchanged one when the test could not decide). */
export interface AIKeyTestResult {
  keyId: number
  isValid: boolean
  status: AIKeyStatus
  errorKind: string
  modelCode: string
  inputTokens: number
  outputTokens: number
}

/** An active AI provider of the provider filter (`AICustomerKey/GetAIProviderList`). */
export interface AIKeyProviderOption {
  id: number
  code: string
  name: string
  kind: number
}

/** A customer of the customer filter (`AICustomer/GetAICustomerList`): only the id and the name are read. */
export interface AIKeyAccountOption {
  id: number
  tenantName: string
}

/** The query of the customer select: one page of customers that match the typed text. */
export type AIKeyAccountChoiceQuery = PageQuery

/** A model of a provider for the Models select of the key dialogs (`AIProvider/GetAIModelList`); only the columns the select reads. An inactive model is not offered. */
export interface AIProviderModelOption {
  id: number
  providerId: number
  modelCode: string
  displayName: string
  isActive: boolean
}

/** The token limit and models a key save or key edit carries (`AIKeyLimitModelDTO`): a null or 0 limit means no limit; no model ids and no new model codes mean every model of the provider. */
export interface AIKeyLimitInput {
  tokenLimit: number | null
  /** Only with a limit; null otherwise. */
  limitPeriod: AIKeyLimitPeriod | null
  modelIds: number[]
  /** Model codes of the provider that do not exist yet (at most 20, each trimmed, distinct): the API creates each as an active model of the provider with the code as its display name. */
  newModelCodes: string[]
}

/**
 * The values of the add platform key form (and of the Edit Key dialog, which fills the provider, the label, the limit and the models and leaves the key empty: a typed key replaces the stored one): the provider
 * is text (the select value); the key is write-only and kept only while the dialog is open. The limit is text (digits); `limitPeriod` is `'1'` Total or `'2'` Monthly; `modelIds` are text ids (none = every model of the provider).
 */
export interface AIPlatformKeyFormValues {
  providerId: string
  label: string
  apiKey: string
  tokenLimit: string
  limitPeriod: string
  modelIds: string[]
  /** The model codes the person typed and added as new models (the Models control's created entries). */
  newModelCodes: string[]
}

/** The body of the platform key add (`AICustomerKey/AddAIPlatformKey`). The key is write-only: the API encrypts it and never returns it. */
export interface AIPlatformKeyInput extends AIKeyLimitInput {
  providerId: number
  label: string
  apiKey: string
}

/**
 * The body of an Edit Key save (`AICustomerKey/UpdateAIKey`): the label, the optional new API key, and the limit and models as a full replacement (so the current model ids are always sent). A missing `apiKey`
 * keeps the stored key; the key is write-only: the API encrypts it and never returns it. The provider is not part of it: it never changes.
 */
export interface AIKeyUpdateInput extends AIKeyLimitInput {
  id: number
  label: string
  apiKey?: string
}

/** The status change waiting for the answer of the confirm dialog. */
export interface AIKeyPendingStatus {
  row: AIKeyRow
  status: AIKeySettableStatus
}

/** The outcome of a connection test shown in the "Connection Test" dialog. */
export interface AIKeyTestedKey {
  label: string
  result: AIKeyTestResult
}
