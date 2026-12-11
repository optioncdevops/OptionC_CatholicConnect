import type { Option } from '@app/components/formControls'
import { formatInteger } from '@app/utilities/numberFormat'
import { idToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AIKeyAccountOption, AIKeyLimitInput, AIKeyLimitPeriod, AIKeyModelRef, AIKeyProviderOption, AIKeyRow, AIKeySource, AIKeyStatus, AIKeyUpdateInput, AIPlatformKeyFormValues, AIPlatformKeyInput,
  AIProviderModelOption,
} from '../types/AIKey.types'
import { AI_KEY_LIMIT_PERIOD, AI_KEY_LIMIT_PERIOD_TEXT } from '../validators/AIKey.validator'

/** The routes of the AI Keys screen (one page: the list) and the edit form of an AI customer, where a client key is added (AI Customers module; the id travels in `location.state`). */
export const AI_KEY_PATHS = Object.freeze({
  list: '/ai-keys',
  customerEdit: '/edit-ai-customer',
} as const)

/** Where a key comes from; the values are what the API stores. */
export const AI_KEY_SOURCE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Platform' },
  { value: '2', label: 'Client' },
])

/** The statuses of a key; the values are what the API stores. */
export const AI_KEY_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Active' },
  { value: '2', label: 'Invalid' },
  { value: '3', label: 'Disabled' },
])

/** How the token limit of a key counts; the values are what the API stores (the period as text). */
export const AI_KEY_LIMIT_PERIOD_OPTIONS: readonly Option[] = Object.freeze([
  { value: AI_KEY_LIMIT_PERIOD_TEXT.total, label: 'Total' },
  { value: AI_KEY_LIMIT_PERIOD_TEXT.monthly, label: 'Monthly' },
])

/** The badge colour of a status. */
export const AI_KEY_STATUS_TONES: Readonly<Record<AIKeyStatus, 'success' | 'danger' | 'neutral'>> = Object.freeze({ 1: 'success', 2: 'danger', 3: 'neutral' })

const labelOf = (options: readonly Option[], value: number): string => options.find((option) => option.value === String(value))?.label ?? '-'

/** The text of a key source for a grid cell. */
export const aiKeySourceLabel = (value: AIKeySource): string => labelOf(AI_KEY_SOURCE_OPTIONS, value)

/** The text of a key status for a grid cell. */
export const aiKeyStatusLabel = (value: AIKeyStatus): string => labelOf(AI_KEY_STATUS_OPTIONS, value)

/** What the Models column shows: the names of the models of the key joined, or "All Models" when the key serves every model of its provider. */
export const aiKeyModelsText = (models: readonly AIKeyModelRef[]): string => (models.length === 0 ? 'All Models' : joinFilled(models.map((model) => model.displayName)))

/** What the Token Limit column shows: "No Limit", or the limit with how it counts (for example `1,000,000 (Monthly)`). */
export const aiKeyLimitText = (tokenLimit: number | null, limitPeriod: AIKeyLimitPeriod | null): string => {
  if (tokenLimit === null) return 'No Limit'
  return limitPeriod === null ? formatInteger(tokenLimit) : `${formatInteger(tokenLimit)} (${labelOf(AI_KEY_LIMIT_PERIOD_OPTIONS, limitPeriod)})`
}

/** What the Used column shows: the tokens counted against the limit (the total used when there is no limit). */
export const aiKeyUsedText = (tokensUsed: number): string => formatInteger(tokensUsed)

/** What the Remaining column shows: the tokens left under the limit, or `-` when the key has no limit. */
export const aiKeyRemainingText = (tokensRemaining: number | null): string => formatInteger(tokensRemaining)

/** The customers as select options. */
export const accountOptions = (accounts: readonly AIKeyAccountOption[]): Option[] => accounts.map((account) => ({ value: idToText(account.id), label: account.tenantName }))

/** The providers as select options. */
export const providerOptions = (providers: readonly AIKeyProviderOption[]): Option[] => providers.map((provider) => ({ value: idToText(provider.id), label: provider.name }))

/** A new add platform key form: nothing chosen or typed yet, no limit (Total when one is typed) and every model of the provider. */
export const emptyAIPlatformKey = (): AIPlatformKeyFormValues => ({
  providerId: '',
  label: '',
  apiKey: '',
  tokenLimit: '',
  limitPeriod: AI_KEY_LIMIT_PERIOD_TEXT.total,
  modelIds: [],
  newModelCodes: [],
})

/** The Edit Key dialog filled from a key row: its provider, label, limit (empty when none), period (Total when none) and the ids of its models (empty = every model); the API key is always empty (it is never shown). */
export const toKeyEditFormValues = (row: AIKeyRow): AIPlatformKeyFormValues => ({
  ...emptyAIPlatformKey(),
  providerId: idToText(row.providerId),
  label: row.label,
  tokenLimit: row.tokenLimit === null ? '' : String(row.tokenLimit),
  limitPeriod: String(row.limitPeriod ?? AI_KEY_LIMIT_PERIOD.total),
  modelIds: row.models.map((model) => idToText(model.modelId)),
})

/** True when the typed token limit is a number above 0 (empty or 0 means no limit). */
export const hasKeyLimit = (text: string): boolean => (toNumberOrUndefined(text) ?? 0) > 0

/** The period the form holds (`'1'` or `'2'`, checked by the validator) as the API's value. */
const toLimitPeriod = (value: string): AIKeyLimitPeriod => (value === AI_KEY_LIMIT_PERIOD_TEXT.monthly ? AI_KEY_LIMIT_PERIOD.monthly : AI_KEY_LIMIT_PERIOD.total)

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
const toKeyLimitFields = (v: AIPlatformKeyFormValues): AIKeyLimitInput => {
  const limit = hasKeyLimit(v.tokenLimit) ? toNumberOrUndefined(v.tokenLimit) : undefined
  return {
    tokenLimit: limit ?? null,
    limitPeriod: limit === undefined ? null : toLimitPeriod(v.limitPeriod),
    modelIds: v.modelIds.flatMap((text) => toPositiveInt(text) ?? []),
    newModelCodes: distinctModelCodes(v.newModelCodes),
  }
}

/** The body of the platform key add: the label and the key without the spaces around them (the provider is checked by the validator), with the limit and models. */
export const toPlatformKeyInput = (v: AIPlatformKeyFormValues): AIPlatformKeyInput => ({ providerId: toPositiveInt(v.providerId) ?? 0, label: v.label.trim(), apiKey: v.apiKey.trim(), ...toKeyLimitFields(v) })

/** The body of the Edit Key save: the label and, only when one was typed, the new key (both without the spaces around them), with the limit and models as a full replacement. */
export const toKeyUpdateInput = (id: number, v: AIPlatformKeyFormValues): AIKeyUpdateInput => ({ id, label: v.label.trim(), ...(v.apiKey.trim() === '' ? {} : { apiKey: v.apiKey.trim() }), ...toKeyLimitFields(v) })

/** True when a typed text is the code of a model option: the option labels read "Display Name (code)", and the comparison ignores case. */
export const modelLabelHasCode = (text: string, optionLabel: string): boolean => optionLabel.toLowerCase().endsWith(`(${text.trim().toLowerCase()})`)

/** The models the Models select of a key dialog lists: the active models of the provider as "Display Name (code)", plus `kept` (the models the key already has, which stay listed even when no longer active). */
export const keyModelOptions = (models: readonly AIProviderModelOption[], kept: readonly number[] = []): Option[] =>
  models.filter((model) => model.isActive || kept.includes(model.id)).map((model) => ({ value: idToText(model.id), label: `${model.displayName} (${model.modelCode})` }))
