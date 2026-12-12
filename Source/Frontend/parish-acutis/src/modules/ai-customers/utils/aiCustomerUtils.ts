import type { Option } from '@app/components/formControls'
import { formatInteger } from '@app/utilities/numberFormat'
import { emptyToUndefined, idToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AICustomerCreateInput, AICustomerDetail, AICustomerFormValues, AICustomerKey, AICustomerKeyDraft, AICustomerKeyFormValues, AICustomerKeyInput, AICustomerKeyLimitInput, AICustomerKeyMode,
  AICustomerKeyRow, AICustomerKeySource, AICustomerKeyUpdateInput, AICustomerLanguage, AICustomerPendingKey, AICustomerPlatformKeyInput, AICustomerSettingsInput, AICustomerStatus, AICustomerModel,
  AICustomerSummary, AICustomerTenantType, AICustomerTestMessageFormValues, AICustomerTestMessageInput, AICustomerUpdateInput, AIDioceseOption, AIKeyLimitPeriod, AIModelOption,
  AIModelOptionQuery, AIModelSizeTier, AIParishOption, AIPlatformKeyOption, AIProviderModelOption, AIProviderOption,
} from '../types/AICustomer.types'
import { AI_CUSTOMER_KEY_LIMIT_PERIOD, AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT, AI_CUSTOMER_KEY_SOURCE, AI_CUSTOMER_KEY_STATUS, AI_CUSTOMER_KEY_TYPE } from '../validators/AICustomer.validator'

/** The routes of the AI customer screens (rule F-22): the list, the add and edit form (the id travels in `location.state`) and the users of one customer. */
export const AI_CUSTOMER_PATHS = Object.freeze({
  list: '/ai-customers',
  add: '/add-ai-customer',
  edit: '/edit-ai-customer',
  users: '/ai-customer-users',
} as const)

/** The kinds of customer; the values are what the API stores. */
export const AI_CUSTOMER_TENANT_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Parish' },
])

/** The key mode a list row still carries (the old single-key model): the values are what the API stores. */
export const AI_CUSTOMER_KEY_MODE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Platform Key' },
  { value: '2', label: 'Client Key' },
])

/** The kinds of key the Add Key dialog offers (and the "Type" column shows); the values are the key source as text. */
export const AI_CUSTOMER_KEY_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: AI_CUSTOMER_KEY_TYPE.own, label: 'Own Key' },
  { value: AI_CUSTOMER_KEY_TYPE.platform, label: 'Platform Key' },
])

/** How the token limit of a key counts; the values are what the API stores (the period as text). */
export const AI_CUSTOMER_KEY_LIMIT_PERIOD_OPTIONS: readonly Option[] = Object.freeze([
  { value: AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT.total, label: 'Total' },
  { value: AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT.monthly, label: 'Monthly' },
])

/** The statuses of a key credential; the values are what the API stores. */
const KEY_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: String(AI_CUSTOMER_KEY_STATUS.active), label: 'Active' },
  { value: String(AI_CUSTOMER_KEY_STATUS.invalid), label: 'Invalid' },
  { value: String(AI_CUSTOMER_KEY_STATUS.disabled), label: 'Disabled' },
])

/** The badge colour of a key row status. */
export type AICustomerKeyTone = 'success' | 'warning' | 'danger' | 'neutral' | 'info'

const KEY_STATUS_TONES: Readonly<Record<number, AICustomerKeyTone>> = Object.freeze({
  [AI_CUSTOMER_KEY_STATUS.active]: 'success',
  [AI_CUSTOMER_KEY_STATUS.invalid]: 'danger',
  [AI_CUSTOMER_KEY_STATUS.disabled]: 'neutral',
})

/** The default language of the assistant; the values are what the API stores. */
export const AI_CUSTOMER_LANGUAGE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'en', label: 'English' },
  { value: 'es', label: 'Spanish' },
  { value: 'auto', label: 'Auto' },
])

/** The statuses of a list row (derived by the API); the values are what the API filters by. */
export const AI_CUSTOMER_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Active' },
  { value: '2', label: 'Warning' },
  { value: '3', label: 'Blocked' },
  { value: '4', label: 'Disabled' },
])

/** The badge colour of a status. */
export const AI_CUSTOMER_STATUS_TONES: Readonly<Record<AICustomerStatus, 'success' | 'warning' | 'danger' | 'neutral'>> = Object.freeze({
  1: 'success',
  2: 'warning',
  3: 'danger',
  4: 'neutral',
})

/** The tenant value the form and the API share. */
const TENANT_DIOCESE = '1'

/** What the "Key" column of the keys table shows for a key that is not saved yet. */
const NOT_SAVED_YET = 'Not Saved Yet'

/** What it shows for a platform key whose link to the customer is switched off. */
const NOT_LINKED = 'Unlinked'

/** The four bullets that stand for the hidden part of a key. */
const KEY_MASK = '••••'

const labelOf = (options: readonly Option[], value: string | number): string => options.find((option) => option.value === String(value))?.label ?? ''

/** The text of a kind of customer for a grid cell. */
export const aiCustomerTenantTypeLabel = (value: AICustomerTenantType): string => labelOf(AI_CUSTOMER_TENANT_TYPE_OPTIONS, value)

/** The text of a key mode for a grid cell. */
export const aiCustomerKeyModeLabel = (value: AICustomerKeyMode): string => labelOf(AI_CUSTOMER_KEY_MODE_OPTIONS, value)

/** The text of a status for a grid cell. */
export const aiCustomerStatusLabel = (value: AICustomerStatus): string => labelOf(AI_CUSTOMER_STATUS_OPTIONS, value)

/** True for the statuses that stop the assistant (Blocked, Disabled): the edit form then shows the reason the API gives. */
export const aiCustomerHasBlockingStatus = (value: AICustomerStatus): boolean => value === 3 || value === 4

/** The key a grid cell shows: the customer's own key with its provider when the row has one, else the key mode the row carries (the list has no count of keys). */
export const aiCustomerKeyText = (row: AICustomerSummary): string => {
  if (row.clientProviderName) return `${aiCustomerKeyModeLabel(2)} (${row.clientProviderName})`
  return aiCustomerKeyModeLabel(row.keyMode)
}

/** The text of a key type ("Own Key", "Platform Key") for a grid cell. */
export const aiCustomerKeyTypeLabel = (source: AICustomerKeySource): string => labelOf(AI_CUSTOMER_KEY_TYPE_OPTIONS, source)

/** The key as a grid cell shows it: four bullets and the last four characters (the key itself is never known to the page); `-` when there are none. */
export const aiCustomerMaskedKey = (last4: string | null): string => {
  const tail = emptyToUndefined(last4)
  return tail ? `${KEY_MASK}${tail}` : '-'
}

/** The text and colour of the status of a key credential (the status the API stores: 1 active, 2 invalid, 3 disabled). */
export const aiCustomerKeyStatusView = (status: number): { label: string; tone: AICustomerKeyTone } => ({ label: labelOf(KEY_STATUS_OPTIONS, status) || '-', tone: KEY_STATUS_TONES[status] ?? 'neutral' })

/** What the Status column of a key row shows: the credential status, "Unlinked" for a platform key that is switched off, "Not Saved Yet" for a pending key. */
export const aiCustomerKeyRowStatus = (row: AICustomerKeyRow): { label: string; tone: AICustomerKeyTone } => {
  if (row.status === null) return { label: NOT_SAVED_YET, tone: 'info' }
  if (row.source === AI_CUSTOMER_KEY_SOURCE.platform && !row.isLinkActive) return { label: NOT_LINKED, tone: 'neutral' }
  return aiCustomerKeyStatusView(row.status)
}

/** The alert colour of an API answer: success for 2xx, warning for a refusal (4xx), danger for a failure (5xx). */
export const aiCustomerResultTone = (statusCode: number): 'success' | 'warning' | 'danger' => {
  if (statusCode < 300) return 'success'
  return statusCode < 500 ? 'warning' : 'danger'
}

/** What the Models column shows: the names of the models of the key joined, or "All Models" when the key serves every model of its provider. */
export const aiCustomerKeyModelsText = (modelNames: readonly string[]): string => (modelNames.length === 0 ? 'All Models' : joinFilled(modelNames))

/** What the Token Limit column shows: "No Limit", or the limit with how it counts (for example `1,000,000 (Monthly)`). */
export const aiCustomerKeyLimitText = (tokenLimit: number | null, limitPeriod: AIKeyLimitPeriod | null): string => {
  if (tokenLimit === null) return 'No Limit'
  return limitPeriod === null ? formatInteger(tokenLimit) : `${formatInteger(tokenLimit)} (${labelOf(AI_CUSTOMER_KEY_LIMIT_PERIOD_OPTIONS, limitPeriod)})`
}

/** What the Used column shows: the tokens counted against the limit (the total used when there is no limit); `-` for a key that is not saved yet. */
export const aiCustomerKeyUsedText = (tokensUsed: number | null): string => formatInteger(tokensUsed)

/** What the Remaining column shows: the tokens left under the limit, or `-` when the key has no limit or is not saved yet. */
export const aiCustomerKeyRemainingText = (tokensRemaining: number | null): string => formatInteger(tokensRemaining)

/** The id a screen of this module received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const aiCustomerIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** A new form: a diocese customer, enabled, language Auto, with no keys, nobody allowed yet and no consent. */
export const emptyAICustomer = (): AICustomerFormValues => ({
  tenantType: TENANT_DIOCESE,
  dioceseId: '',
  parishId: '',
  isEnabled: true,
  assistantName: '',
  greeting: '',
  tone: '',
  defaultLanguage: 'auto',
  supportContactTextEn: '',
  supportContactTextEs: '',
  pendingKeys: [],
  allowAllUsers: false,
  dataPolicyVersion: '',
  consentProviderId: '',
  acceptedByName: '',
  acceptedOn: '',
  consentReference: '',
  modelIds: [],
  defaultModelId: '',
})

/** The saved models the form can keep: a model of another provider (stale) or one that is no longer active would be refused by the API, so the form drops it. */
export const usableSavedModels = (models: readonly AICustomerModel[]): AICustomerModel[] => models.filter((model) => !model.isStale && model.isActive)

/**
 * Fills the edit form from the API record. The keys are not part of the form (the keys table reads and saves them on their own). The consent fields start empty:
 * the API adds a new consent record every time a save carries them, so the latest one is shown read-only and a new one is typed only when it changes.
 */
export const toFormValues = (detail: AICustomerDetail): AICustomerFormValues => {
  const { account } = detail
  return {
    tenantType: String(account.tenantType),
    dioceseId: idToText(account.dioceseId),
    parishId: idToText(account.parishId),
    isEnabled: account.isEnabled,
    assistantName: account.assistantName ?? '',
    greeting: account.greeting ?? '',
    tone: account.tone ?? '',
    defaultLanguage: account.defaultLanguage,
    supportContactTextEn: account.supportContactTextEn ?? '',
    supportContactTextEs: account.supportContactTextEs ?? '',
    pendingKeys: [],
    allowAllUsers: account.allowAllUsers,
    dataPolicyVersion: '',
    consentProviderId: '',
    acceptedByName: '',
    acceptedOn: '',
    consentReference: '',
    modelIds: usableSavedModels(detail.models).map((model) => idToText(model.modelId)),
    defaultModelId: idToText(usableSavedModels(detail.models).find((model) => model.isDefault)?.modelId),
  }
}

/** The kind of customer the form holds (`'1'` or `'2'`, checked by the validator) as the API's value. */
const toTenantType = (value: string): AICustomerTenantType => (value === TENANT_DIOCESE ? 1 : 2)

/** The language the form holds (`'en'`, `'es'` or `'auto'`, checked by the validator) as the API's value. */
const toLanguage = (value: string): AICustomerLanguage => (value === 'en' || value === 'es' ? value : 'auto')

/**
 * The settings both calls send (no key field: the keys are saved by their own calls). The child parishes are sent only for a diocese. Empty optional text is null; the consent fields are
 * all set or all null (the validator checks that).
 */
const toSettings = (v: AICustomerFormValues): AICustomerSettingsInput => {
  const modelIds = v.modelIds.flatMap((text) => toPositiveInt(text) ?? [])
  return {
    isEnabled: v.isEnabled,
    defaultLanguage: toLanguage(v.defaultLanguage),
    assistantName: emptyToUndefined(v.assistantName) ?? null,
    greeting: emptyToUndefined(v.greeting) ?? null,
    tone: emptyToUndefined(v.tone) ?? null,
    supportContactTextEn: emptyToUndefined(v.supportContactTextEn) ?? null,
    supportContactTextEs: emptyToUndefined(v.supportContactTextEs) ?? null,
    allowAllUsers: v.allowAllUsers,
    dataPolicyVersion: emptyToUndefined(v.dataPolicyVersion) ?? null,
    consentProviderId: toPositiveInt(v.consentProviderId) ?? null,
    acceptedByName: emptyToUndefined(v.acceptedByName) ?? null,
    acceptedOn: emptyToUndefined(v.acceptedOn) ?? null,
    consentReference: emptyToUndefined(v.consentReference) ?? null,
    modelIds,
    defaultModelId: modelIds.length > 0 ? toPositiveInt(v.defaultModelId) ?? null : null,
  }
}

/** The body of an add: the kind, the diocese (a diocese customer) or the parish (a parish customer; the API takes its diocese from the parish) and the settings. */
export const toCreateInput = (v: AICustomerFormValues): AICustomerCreateInput => {
  const isDiocese = v.tenantType === TENANT_DIOCESE
  return {
    ...toSettings(v),
    tenantType: toTenantType(v.tenantType),
    dioceseId: isDiocese ? toPositiveInt(v.dioceseId) ?? null : null,
    parishId: isDiocese ? null : toPositiveInt(v.parishId) ?? null,
  }
}

/** The body of an update: the id and the settings. */
export const toUpdateInput = (id: number, v: AICustomerFormValues): AICustomerUpdateInput => ({ ...toSettings(v), id })

/** A new Add Key dialog: an own key, nothing chosen or typed yet, no limit (Total when one is typed) and every model of the provider. */
export const emptyAICustomerKey = (): AICustomerKeyFormValues => ({
  keyType: AI_CUSTOMER_KEY_TYPE.own,
  providerId: '',
  label: '',
  apiKey: '',
  platformCredentialId: '',
  tokenLimit: '',
  limitPeriod: AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT.total,
  modelIds: [],
  newModelCodes: [],
})

/** The Edit Key dialog filled from a saved own key: its provider, label, limit (empty when none), period (Total when none) and the ids of its models (empty = every model); the API key is always empty (it is never shown). */
export const toKeyEditFormValues = (row: AICustomerKeyRow): AICustomerKeyFormValues => ({
  ...emptyAICustomerKey(),
  providerId: idToText(row.providerId),
  label: row.label ?? '',
  tokenLimit: row.tokenLimit === null ? '' : String(row.tokenLimit),
  limitPeriod: String(row.limitPeriod ?? AI_CUSTOMER_KEY_LIMIT_PERIOD.total),
  modelIds: row.modelIds.map(idToText),
})

/** The period the form holds (`'1'` or `'2'`, checked by the validator) as the API's value. */
const toLimitPeriod = (value: string): AIKeyLimitPeriod => (value === AI_CUSTOMER_KEY_LIMIT_PERIOD_TEXT.monthly ? AI_CUSTOMER_KEY_LIMIT_PERIOD.monthly : AI_CUSTOMER_KEY_LIMIT_PERIOD.total)

/** True when the typed token limit is a number above 0 (empty or 0 means no limit). */
export const hasKeyLimit = (text: string): boolean => (toNumberOrUndefined(text) ?? 0) > 0

/** The model codes the person added as new models, each trimmed, empty ones and repeats (ignoring case) dropped. */
const distinctModelCodes = (codes: readonly string[]): string[] => {
  const seen = new Set<string>()
  return codes.map((code) => code.trim()).filter((code) => {
    const key = code.toLowerCase()
    if (code === '' || seen.has(key)) return false
    seen.add(key)
    return true
  })
}

/** The limit and models of the dialog for the API: no limit (null) when the field is empty or 0, the period only with a limit, the chosen model ids and the distinct new model codes. */
const toKeyLimitFields = (v: AICustomerKeyFormValues): AICustomerKeyLimitInput => {
  const limit = hasKeyLimit(v.tokenLimit) ? toNumberOrUndefined(v.tokenLimit) : undefined
  return {
    tokenLimit: limit ?? null,
    limitPeriod: limit === undefined ? null : toLimitPeriod(v.limitPeriod),
    modelIds: v.modelIds.flatMap((text) => toPositiveInt(text) ?? []),
    newModelCodes: distinctModelCodes(v.newModelCodes),
  }
}

/** The names of the chosen models (as the model list names them) and then the new model codes, for the table row of a key that is not saved yet. */
const chosenModelNames = (v: AICustomerKeyFormValues, models: readonly AIProviderModelOption[]): string[] => [
  ...v.modelIds.flatMap((text) => models.find((model) => idToText(model.id) === text)?.displayName ?? []),
  ...distinctModelCodes(v.newModelCodes),
]

/**
 * The key the Add Key dialog describes: an own key (the provider, the label, the trimmed key, its limit and models) or the chosen platform key (its provider, label, last four characters and the
 * limit and models it already has). The names are for the table row; `models` are the models of the chosen provider.
 */
export const toKeyDraft = (v: AICustomerKeyFormValues, providers: readonly AIProviderOption[], platformKeys: readonly AIPlatformKeyOption[], models: readonly AIProviderModelOption[]): AICustomerKeyDraft => {
  if (v.keyType === AI_CUSTOMER_KEY_TYPE.platform) {
    const platform = platformKeys.find((key) => idToText(key.id) === v.platformCredentialId)
    return {
      source: AI_CUSTOMER_KEY_SOURCE.platform,
      providerId: platform?.providerId ?? 0,
      providerName: platform?.providerName ?? '',
      label: platform?.label ?? '',
      apiKey: '',
      credentialId: platform?.id ?? null,
      last4: platform?.last4 ?? null,
      tokenLimit: platform?.tokenLimit ?? null,
      limitPeriod: platform?.limitPeriod ?? null,
      modelIds: platform?.models.map((model) => model.modelId) ?? [],
      modelNames: platform?.models.map((model) => model.displayName) ?? [],
      newModelCodes: [],
    }
  }
  const providerId = toPositiveInt(v.providerId) ?? 0
  const { tokenLimit, limitPeriod, modelIds, newModelCodes } = toKeyLimitFields(v)
  return {
    source: AI_CUSTOMER_KEY_SOURCE.own,
    providerId,
    providerName: providers.find((provider) => provider.id === providerId)?.name ?? '',
    label: v.label.trim(),
    apiKey: v.apiKey.trim(),
    credentialId: null,
    last4: null,
    tokenLimit,
    limitPeriod,
    modelIds,
    modelNames: chosenModelNames(v, models),
    newModelCodes,
  }
}

/** The body of the own key call for a key (the label is left out when empty, so the API uses its default; no limit and no model means none and every model). */
export const toKeyInput = (accountId: number, key: AICustomerKeyDraft): AICustomerKeyInput => ({
  accountId,
  providerId: key.providerId,
  label: emptyToUndefined(key.label),
  apiKey: key.apiKey,
  tokenLimit: key.tokenLimit,
  limitPeriod: key.limitPeriod,
  modelIds: key.modelIds,
  newModelCodes: key.newModelCodes,
})

/** The body of the Edit Key save of a saved own key: the label and, only when one was typed, the new key (both without the spaces around them), with the limit and models as a full replacement. */
export const toKeyUpdateInput = (id: number, v: AICustomerKeyFormValues): AICustomerKeyUpdateInput => ({ id, label: v.label.trim(), ...(v.apiKey.trim() === '' ? {} : { apiKey: v.apiKey.trim() }), ...toKeyLimitFields(v) })

/** The body of the platform key link call for a key. */
export const toPlatformKeyInput = (accountId: number, key: AICustomerKeyDraft): AICustomerPlatformKeyInput => ({ accountId, credentialId: key.credentialId ?? 0 })

/** The pending keys with one more at the end (numbered after the last one). */
export const withPendingKey = (pending: readonly AICustomerPendingKey[], key: AICustomerKeyDraft): AICustomerPendingKey[] => [...pending, { ...key, seq: Math.max(0, ...pending.map((item) => item.seq)) + 1 }]

/** The pending keys without the one with this number. */
export const withoutPendingKey = (pending: readonly AICustomerPendingKey[], seq: number): AICustomerPendingKey[] => pending.filter((item) => item.seq !== seq)

/** The rows of the keys table: the saved keys as the API lists them, then the keys added on the Add page and not saved yet. */
export const toKeyRows = (saved: readonly AICustomerKey[], pending: readonly AICustomerPendingKey[]): AICustomerKeyRow[] => [
  ...saved.map((key): AICustomerKeyRow => ({
    rowId: idToText(key.keyId),
    keyId: key.keyId,
    pendingSeq: null,
    source: key.source,
    providerId: key.providerId,
    providerName: key.providerName,
    label: emptyToUndefined(key.label) ?? null,
    last4: key.last4,
    status: key.status,
    isLinkActive: key.isLinkActive,
    usedForProvider: key.usedForProvider,
    lastValidatedOn: key.lastValidatedOn,
    tokenLimit: key.tokenLimit,
    limitPeriod: key.limitPeriod,
    tokensUsed: key.tokensUsed,
    tokensRemaining: key.tokensRemaining,
    modelIds: key.models.map((model) => model.modelId),
    modelNames: key.models.map((model) => model.displayName),
  })),
  ...pending.map((key): AICustomerKeyRow => ({
    rowId: `new${idToText(key.seq)}`,
    keyId: null,
    pendingSeq: key.seq,
    source: key.source,
    providerId: key.providerId,
    providerName: key.providerName,
    label: emptyToUndefined(key.label) ?? null,
    last4: key.last4,
    status: null,
    isLinkActive: false,
    usedForProvider: false,
    lastValidatedOn: null,
    tokenLimit: key.tokenLimit,
    limitPeriod: key.limitPeriod,
    tokensUsed: null,
    tokensRemaining: null,
    modelIds: key.modelIds,
    modelNames: key.modelNames,
  })),
]

/** The ids of the platform keys the customer already has (saved or pending): the Add Key dialog does not offer them again. */
export const linkedPlatformKeyIds = (saved: readonly AICustomerKey[], pending: readonly AICustomerPendingKey[]): number[] => [
  ...saved.filter((key) => key.source === AI_CUSTOMER_KEY_SOURCE.platform).map((key) => key.keyId),
  ...pending.flatMap((key) => key.credentialId ?? []),
]

/** The platform keys the Add Key dialog offers: "Provider - Label (...Last4)", without the ones the customer has; a key that is not active is listed but cannot be chosen. */
export const platformKeyOptions = (keys: readonly AIPlatformKeyOption[], linkedIds: readonly number[]): Option[] =>
  keys
    .filter((key) => !linkedIds.includes(key.id))
    .map((key) => ({ value: idToText(key.id), label: `${key.providerName} - ${key.label}${key.last4 ? ` (...${key.last4})` : ''}`, disabled: key.status !== AI_CUSTOMER_KEY_STATUS.active }))

/** A list of the API as select options (the id as text). */
export const dioceseOptions = (dioceses: readonly AIDioceseOption[]): Option[] => dioceses.map((diocese) => ({ value: idToText(diocese.dioceseId), label: diocese.dioceseName }))
export const parishOptions = (parishes: readonly AIParishOption[]): Option[] => parishes.map((parish) => ({ value: idToText(parish.id), label: parish.name }))
export const providerOptions = (providers: readonly AIProviderOption[]): Option[] => providers.map((provider) => ({ value: idToText(provider.id), label: provider.name }))

/** The models the Models select of a key dialog lists: the active models of the provider as "Display Name (code)", plus `kept` (the models the key already has, which stay listed even when no longer active). */
export const keyModelOptions = (models: readonly AIProviderModelOption[], kept: readonly number[] = []): Option[] =>
  models.filter((model) => model.isActive || kept.includes(model.id)).map((model) => ({ value: idToText(model.id), label: `${model.displayName} (${model.modelCode})` }))

/** True when a typed text is the code of a model option: the option labels read "Display Name (code)", and the comparison ignores case. */
export const modelLabelHasCode = (text: string, optionLabel: string): boolean => optionLabel.toLowerCase().endsWith(`(${text.trim().toLowerCase()})`)

/** The text of a model size. */
const MODEL_SIZE_LABELS: Readonly<Record<AIModelSizeTier, string>> = Object.freeze({ 1: 'Small', 2: 'Medium', 3: 'Large' })

/** A model as the select shows it: its name and, when it is classified, its size (for example `Gemini Flash (Small)`). */
export const aiModelChoiceLabel = (displayName: string, sizeTier: AIModelSizeTier | null): string => (sizeTier === null ? displayName : `${displayName} (${MODEL_SIZE_LABELS[sizeTier]})`)

/** The provider names of the keys of the table, by provider id: the model options carry only the id. */
export const providerNamesOf = (rows: readonly AICustomerKeyRow[]): ReadonlyMap<number, string> => new Map(rows.map((row) => [row.providerId, row.providerName]))

/** The models the Models select lists: "Provider - Model (Size)". */
export const modelChoiceOptions = (models: readonly AIModelOption[], providerNames: ReadonlyMap<number, string>): Option[] =>
  models.map((model) => {
    const label = aiModelChoiceLabel(model.displayName, model.sizeTier)
    const providerName = providerNames.get(model.providerId)
    return { value: idToText(model.id), label: providerName ? `${providerName} - ${label}` : label }
  })

/** The models the Default Model select lists: only the ones chosen in the Models select. */
export const defaultModelChoiceOptions = (models: readonly AIModelOption[], chosenIds: readonly string[], providerNames: ReadonlyMap<number, string>): Option[] =>
  modelChoiceOptions(models.filter((model) => chosenIds.includes(idToText(model.id))), providerNames)

/**
 * The query of the model options for the keys of the table. Keys not saved yet (the Add page) are listed by their providers (`providerIds`, which the API prefers); otherwise the customer's
 * own saved keys decide (`accountId`: the providers of its usable keys).
 */
export const modelOptionQueryOf = (accountId: number | undefined, rows: readonly AICustomerKeyRow[]): AIModelOptionQuery => {
  const pendingProviderIds = [...new Set(rows.filter((row) => row.pendingSeq !== null).map((row) => row.providerId))].sort((a, b) => a - b)
  return pendingProviderIds.length > 0 ? { providerIds: joinFilled(pendingProviderIds.map(idToText), ',') } : { accountId }
}

/**
 * The ids of the allowed users after the changes: the ids allowed on the server, with each change applied (true adds the user, false removes). `changes` holds only the users the person
 * switched, so users on other pages that were not touched keep what the server has.
 */
export const applyUserChanges = (allowedIds: readonly number[], changes: ReadonlyMap<number, boolean>): number[] => {
  const result = new Set(allowedIds)
  for (const [userId, allowed] of changes) {
    if (allowed) result.add(userId)
    else result.delete(userId)
  }
  return [...result]
}

/** The starting values of the Send Test Message form. */
export const emptyTestMessage = (): AICustomerTestMessageFormValues => ({ message: '' })

/** The body of the Send Test Message action: the optional message without the spaces around it (left out when empty, so the API sends its default greeting). */
export const toTestMessageInput = (accountId: number, values: AICustomerTestMessageFormValues): AICustomerTestMessageInput => ({ accountId, message: emptyToUndefined(values.message) })

/** The text of the key source of a test (1 platform key, 2 client key). */
export const aiCustomerKeySourceLabel = (value: AICustomerKeyMode): string => labelOf(AI_CUSTOMER_KEY_MODE_OPTIONS, value)
