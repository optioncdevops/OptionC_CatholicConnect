import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The kind of customer as the API stores it: 1 diocese, 2 parish. */
export type AICustomerTenantType = 1 | 2

/** Where the API key comes from: 1 the platform key, 2 the customer's own (client) key. */
export type AICustomerKeyMode = 1 | 2

/** The default language of the assistant as the API sends it: English, Spanish or chosen from each user's own language. */
export type AICustomerLanguage = 'en' | 'es' | 'auto'

/** The derived status of a list row: 1 Active, 2 Warning (token use at or above the warning percent), 3 Blocked (no usable key, no allowed model or the key limit is reached), 4 Disabled. */
export type AICustomerStatus = 1 | 2 | 3 | 4

/** The query of the AI customer list: the shared paging fields and the optional type, diocese, enabled and status filters (omitted = no filter). */
export interface AICustomerListQuery extends PageQuery {
  tenantType?: number
  dioceseId?: number
  isEnabled?: boolean
  status?: number
}

/** A row of the AI customer list (`AICustomer/GetAICustomerList`); no key value is ever in a row. `updatedAt` is a UTC time without `Z`. */
export interface AICustomerSummary {
  id: number
  tenantType: AICustomerTenantType
  dioceseId: number
  dioceseName: string
  parishId: number | null
  parishName: string | null
  /** The parish name for a parish customer, else the diocese name. */
  tenantName: string
  isEnabled: boolean
  keyMode: AICustomerKeyMode
  /** The tokens left under the token limit of the key that serves the default model; null when that key has no limit. */
  balanceTokens: number | null
  status: AICustomerStatus
  /** Why the status is not Active: 0 none, 2 no usable key, 3 no allowed model, 4 the token limit of the key is reached, 5 disabled (1 is retired and never returned). */
  statusReason: number
  /** The reason as the API wrote it (empty for Active and Warning): shown unchanged. */
  statusReasonText: string
  updatedAt: string | null
  allowedUserCount: number
  /** The provider of the active client key, when the customer has one. */
  clientProviderName: string | null
}

/** The account part of the detail (`AICustomer/GetAICustomerById`). */
export interface AICustomerAccount {
  id: number
  tenantType: AICustomerTenantType
  dioceseId: number
  dioceseName: string
  parishId: number | null
  parishName: string | null
  tenantName: string
  isEnabled: boolean
  status: AICustomerStatus
  statusReason: number
  /** The reason as the API wrote it (empty for Active and Warning): shown unchanged. */
  statusReasonText: string
  defaultLanguage: AICustomerLanguage
  assistantName: string | null
  greeting: string | null
  tone: string | null
  supportContactTextEn: string | null
  supportContactTextEs: string | null
  allowAllUsers: boolean
  createdAt: string
  updatedAt: string | null
}

/** The latest data policy consent of the customer (a save with consent fields adds a new one; the history is kept by the API). */
export interface AICustomerConsent {
  id: number
  dataPolicyVersion: string
  providerId: number | null
  providerName: string | null
  acceptedByName: string
  acceptedOn: string
  reference: string | null
}

/** Where a key of the customer comes from: 1 a platform key linked to the customer, 2 the customer's own key. */
export type AICustomerKeySource = 1 | 2

/** How a token limit of a key counts: 1 Total (one time), 2 Monthly (refilled each month). */
export type AIKeyLimitPeriod = 1 | 2

/** A model a key was bought for, as the key lists carry it (`models` of a key row); the list is empty when the key serves every model of its provider. */
export interface AIKeyModelRef {
  keyId: number
  modelId: number
  modelCode: string
  displayName: string
  sizeTier: AIModelSizeTier | null
}

/**
 * A key of the customer (`AICustomer/GetAIAccountKeyList`, also the `keys` of the detail): never the key value, only its provider and the last four characters. `status` is the status of the
 * credential (1 active, 2 invalid, 3 disabled); `isLinkActive` tells whether a platform key is linked on or off; `modelCount` is 0 when every model of the provider is allowed;
 * `usedForProvider` marks the key the chat uses for its provider. `tokenLimit` is null when the key has no limit; `tokensUsed` counts against the limit in the current period (the total used when
 * there is no limit); `tokensRemaining` is null when the key has no limit; `models` is empty when the key serves every model of its provider. Dates are UTC times without `Z`.
 */
export interface AICustomerKey {
  keyId: number
  source: AICustomerKeySource
  providerId: number
  providerName: string
  providerKind: number
  label: string | null
  last4: string | null
  status: number
  isLinkActive: boolean
  expiresOn: string | null
  lastValidatedOn: string | null
  createdAt: string
  modelCount: number
  usedForProvider: boolean
  tokenLimit: number | null
  limitPeriod: AIKeyLimitPeriod | null
  tokensUsed: number
  tokensRemaining: number | null
  models: AIKeyModelRef[]
}

/** The token limit and models an own key save or key edit carries (`AIKeyLimitModelDTO`): a null or 0 limit means no limit; no model ids and no new model codes mean every model of the provider. */
export interface AICustomerKeyLimitInput {
  tokenLimit: number | null
  /** Only with a limit; null otherwise. */
  limitPeriod: AIKeyLimitPeriod | null
  modelIds: number[]
  /** Model codes of the provider that do not exist yet (at most 20, each trimmed, distinct): the API creates each as an active model of the provider with the code as its display name. */
  newModelCodes: string[]
}

/**
 * A key added on the Add page before the customer exists: it is saved after the customer, in the order added. An own key holds the typed key text until then (never shown) and its limit and models;
 * a platform key holds the chosen credential (its limit and models belong to the key and are only shown). `modelNames` is for the table row (the chosen models, then the new model codes).
 */
export interface AICustomerPendingKey {
  /** The order it was added in (1, 2, 3 ...); also the row identity. */
  seq: number
  source: AICustomerKeySource
  providerId: number
  providerName: string
  label: string
  /** The typed key of an own key (write-only, never rendered); empty for a platform key. */
  apiKey: string
  /** The chosen platform key; null for an own key. */
  credentialId: number | null
  /** The last four characters of a platform key; null for an own key. */
  last4: string | null
  tokenLimit: number | null
  limitPeriod: AIKeyLimitPeriod | null
  /** The existing models chosen (empty = every model of the provider, unless new model codes are given). */
  modelIds: number[]
  /** The names of the models for the table row: the chosen models, then the new model codes. */
  modelNames: string[]
  /** The model codes typed as new models (the API creates them when the key is saved); empty for none. */
  newModelCodes: string[]
}

/** A key the Add Key dialog describes, before it is saved or kept as a pending row. */
export type AICustomerKeyDraft = Omit<AICustomerPendingKey, 'seq'>

/** What adding a key to a saved customer needs: the customer and the key (the Add Key dialog's or a pending one). */
export interface AICustomerKeyAddInput {
  accountId: number
  key: AICustomerKeyDraft
}

/** A row of the keys table: a saved key or a pending one (`pendingSeq` is set, `keyId` is null and the status is not known yet). */
export interface AICustomerKeyRow {
  rowId: string
  keyId: number | null
  pendingSeq: number | null
  source: AICustomerKeySource
  providerId: number
  providerName: string
  label: string | null
  last4: string | null
  status: number | null
  isLinkActive: boolean
  usedForProvider: boolean
  lastValidatedOn: string | null
  tokenLimit: number | null
  limitPeriod: AIKeyLimitPeriod | null
  /** The tokens used in the current period; null for a pending key (not known yet). */
  tokensUsed: number | null
  /** The tokens left under the limit; null when the key has no limit or is pending. */
  tokensRemaining: number | null
  /** The ids of the models the key serves; empty = every model of the provider. */
  modelIds: number[]
  /** The names of those models, for the Models column. */
  modelNames: string[]
}

/** The size of a model as the API stores it: 1 Small, 2 Medium, 3 Large (a model that is not classified has none). */
export type AIModelSizeTier = 1 | 2 | 3

/** A model the customer may use, as the detail lists it (`AICustomerModelResult`); the list is empty when every model of the key's provider is allowed. `isStale` is true when the model belongs to a provider the customer no longer has a key for (the form ignores it). */
export interface AICustomerModel {
  modelId: number
  displayName: string
  modelCode: string
  sizeTier: AIModelSizeTier | null
  isDefault: boolean
  providerId: number
  providerName: string
  isActive: boolean
  isStale: boolean
}

/** An active model a customer may be given (`AICustomer/GetAIAccountModelOptionList`). */
export interface AIModelOption {
  id: number
  displayName: string
  modelCode: string
  sizeTier: AIModelSizeTier | null
  providerId: number
}

/** The query of the model options: the providers of keys not saved yet (comma separated ids; they win) or the customer (the providers of its usable keys). */
export interface AIModelOptionQuery {
  accountId?: number
  providerIds?: string
}

/** One AI customer for the edit form: the account, the latest consent, the keys, the number of allowed users and the allowed models (empty = all models of the provider). */
export interface AICustomerDetail {
  account: AICustomerAccount
  consent: AICustomerConsent | null
  keys: AICustomerKey[]
  allowedUserCount: number
  models: AICustomerModel[]
}

/** An active AI provider for the key and consent selects (`AICustomerKey/GetAIProviderList`). */
export interface AIProviderOption {
  id: number
  code: string
  name: string
  kind: number
}

/** A platform key a customer may use (`AICustomerKey/GetAIPlatformKeyList`); `status` is 1 active, 2 invalid, 3 disabled. Its limit and models belong to the key and are shared by every customer linked to it. */
export interface AIPlatformKeyOption {
  id: number
  label: string
  providerId: number
  providerName: string
  last4: string | null
  status: number
  tokenLimit: number | null
  limitPeriod: AIKeyLimitPeriod | null
  models: AIKeyModelRef[]
}

/** A model of a provider for the Models select of the key dialogs (`AIProvider/GetAIModelList`); only the columns the select reads. An inactive model is not offered. */
export interface AIProviderModelOption {
  id: number
  providerId: number
  modelCode: string
  displayName: string
  isActive: boolean
}

/** A diocese of the Add form's select (`Parish/GetParishOptions`, the same list the parish filter uses). */
export interface AIDioceseOption {
  dioceseId: number
  dioceseCode: string
  dioceseName: string
}

/** The option lists the Parish API sends for its forms; this module reads only the dioceses. */
export interface AIDioceseOptions {
  dioceses: AIDioceseOption[]
}

/** A parish of the Add form's select (`Parish/GetParishes`); the other columns of the row are not read. */
export interface AIParishOption {
  id: number
  dioceseId: number
  dioceseName: string
  code: string
  name: string
}

/** The query of the parish select: one page of the parishes of a diocese that match the typed text. */
export interface AIParishChoiceQuery extends PageQuery {
  dioceseId?: number
}

/** The settings both saves send (`AICustomerBaseDTO`); a field that is not set is null. The consent fields are all set or all empty (the API refuses a part). */
export interface AICustomerSettingsInput {
  isEnabled: boolean
  defaultLanguage: AICustomerLanguage
  assistantName: string | null
  greeting: string | null
  tone: string | null
  supportContactTextEn: string | null
  supportContactTextEs: string | null
  allowAllUsers: boolean
  dataPolicyVersion: string | null
  consentProviderId: number | null
  acceptedByName: string | null
  /** `yyyy-MM-dd`. */
  acceptedOn: string | null
  consentReference: string | null
  /** The allowed models: an empty list means every model of the providers of the keys (and clears a saved subset). */
  modelIds: number[]
  /** One of `modelIds`; null lets the platform choose. */
  defaultModelId: number | null
}

/** The body of an add (`AICustomer/SaveAICustomer`): the kind, the diocese or the parish, and the settings. */
export interface AICustomerCreateInput extends AICustomerSettingsInput {
  tenantType: AICustomerTenantType
  dioceseId: number | null
  parishId: number | null
}

/** The body of an update (`AICustomer/UpdateAICustomer`): the id and the settings (the kind, diocese and parish never change). */
export interface AICustomerUpdateInput extends AICustomerSettingsInput {
  id: number
}

/** The body of an own key save (`AICustomerKey/SaveAICustomerKey`): it adds a key with its token limit and models and replaces only the active own key of the same provider. The key is write-only: the API never returns it. A missing label means the API's default. */
export interface AICustomerKeyInput extends AICustomerKeyLimitInput {
  accountId: number
  providerId: number
  label?: string
  apiKey: string
}

/**
 * The body of an Edit Key save of an own key (`AICustomerKey/UpdateAIKey`): the label (empty = the API's default label), the optional new API key and the limit and models as a full replacement (so the current model ids
 * are always sent). A missing `apiKey` keeps the stored key; the key is write-only: the API encrypts it and never returns it. The provider is not part of it: it never changes.
 */
export interface AICustomerKeyUpdateInput extends AICustomerKeyLimitInput {
  id: number
  label: string
  apiKey?: string
}

/** The answer data of an own key save: the new key and the key it replaced (null when none). */
export interface AICustomerKeySaveResult {
  id: number
  replacedKeyId: number | null
}

/** The body of linking a platform key to the customer (`AICustomer/AddAIAccountPlatformKey`). */
export interface AICustomerPlatformKeyInput {
  accountId: number
  credentialId: number
}

/** The body of switching the link of a platform key on or off (`AICustomer/UpdateAIAccountPlatformKey`). */
export interface AICustomerPlatformKeyUpdateInput extends AICustomerPlatformKeyInput {
  isActive: boolean
}

/** The statuses a person may set on an own key (`AICustomerKey/UpdateAIKeyStatus`): 1 active, 3 disabled. */
export type AICustomerKeySettableStatus = 1 | 3

/** The body of enabling or disabling a key (`AICustomerKey/UpdateAIKeyStatus`). */
export interface AICustomerKeyStatusInput {
  id: number
  status: AICustomerKeySettableStatus
}

/** The body of the connection test (`AICustomerKey/TestAIKey`). */
export interface AICustomerKeyTestInput {
  id: number
}

/** The outcome of a connection test (`AIKeyTestResult`); the answer carries it on 200 (accepted), 422 (refused) and 503 (provider busy). `status` is the status the key has now. */
export interface AICustomerKeyTestResult {
  keyId: number
  isValid: boolean
  status: number
  errorKind: string
  modelCode: string
  inputTokens: number
  outputTokens: number
}

/** The values of the Add Key dialog (and of the Edit Key dialog, which fills the provider, the label, the limit and the models and leaves the key empty: a typed key replaces the stored one): `keyType` is `'2'` an own key or `'1'` a platform key; the selects are text ids; the key is write-only and lives only while the dialog is open. The limit is text (digits); `limitPeriod` is `'1'` Total or `'2'` Monthly. */
export interface AICustomerKeyFormValues {
  keyType: string
  providerId: string
  label: string
  apiKey: string
  platformCredentialId: string
  tokenLimit: string
  limitPeriod: string
  /** The chosen existing models as text ids; none chosen (and no new model codes) means every model of the provider. */
  modelIds: string[]
  /** The model codes the person typed and added as new models (the Models control's created entries). */
  newModelCodes: string[]
}

/** What the form keeps; every select and number is text (the validator checks it, `utils` turns it into the typed input). */
export interface AICustomerFormValues {
  tenantType: string
  dioceseId: string
  parishId: string
  isEnabled: boolean
  assistantName: string
  greeting: string
  tone: string
  defaultLanguage: string
  supportContactTextEn: string
  supportContactTextEs: string
  /** The keys added on the Add page, saved after the customer (always empty on an edit, where a key is saved at once). */
  pendingKeys: AICustomerPendingKey[]
  allowAllUsers: boolean
  dataPolicyVersion: string
  consentProviderId: string
  acceptedByName: string
  /** `yyyy-MM-dd`. */
  acceptedOn: string
  consentReference: string
  /** The chosen models as text ids; none chosen means every model of the providers of the keys. */
  modelIds: string[]
  /** The default model as text (`''` = the platform chooses); one of `modelIds`. */
  defaultModelId: string
}

/** A candidate user of the customer (`AICustomerUser/GetAICustomerUserList`) with the allowed flag the API holds. */
export interface AICustomerUser {
  userId: number
  fullName: string
  email: string
  roleName: string | null
  parishId: number | null
  parishName: string | null
  isAllowed: boolean
  language: string | null
}

/** The query of the candidate users: the shared paging fields, the customer, and the optional parish and allowed-only filters. */
export interface AICustomerUserQuery extends PageQuery {
  accountId: number
  parishId?: number
  onlyAllowed?: boolean
}

/** The body of the replace of the allowed users (`AICustomerUser/SaveAICustomerUsers`). */
export interface AICustomerUserSetInput {
  accountId: number
  userIds: number[]
}

/** The body of the Send Test Message action (`AICustomer/SendAICustomerTestMessage`); a missing message means the default greeting text. */
export interface AICustomerTestMessageInput {
  accountId: number
  message?: string
}

/** The outcome of the Send Test Message action (`AITestMessageResult`): the reply as plain text, the model, the key source (1 platform, 2 client) and the token figures of the call. */
export interface AICustomerTestMessageResult {
  reply: string
  modelCode: string
  keySource: AICustomerKeyMode
  inputTokens: number
  outputTokens: number
  cacheReadTokens: number
  cacheWriteTokens: number
  weightedTokens: number
  requestId: number
  latencyMs: number
}

/** The values of the Send Test Message form. */
export interface AICustomerTestMessageFormValues {
  message: string
}
