import type { Option } from '@app/components/formControls'
import { formatDecimal } from '@app/utilities/numberFormat'
import { emptyToUndefined, idToText, joinFilled, toNumberOrUndefined, toPositiveInt, valueToText } from '@app/utilities/valueConvert'
import type {
  AIModelCreateInput, AIModelFormValues, AIModelRow, AIModelSettingsInput, AIModelSizeTier, AIModelUpdateInput, AIProviderAddFormValues, AIProviderAddInput,
  AIProviderFormValues, AIProviderKind, AIProviderRow, AIProviderUpdateInput, AITokenWeightFormValues, AITokenWeightInput, AITokenWeightRow, AIToolChatStatus,
} from '../types/AIProvider.types'

/** The route of the AI Providers & Models screen (one page; its sections are tabs). */
export const AI_PROVIDER_PATHS = Object.freeze({ list: '/ai-providers' } as const)

/** The sections (tabs) of the screen. */
export const AI_PROVIDER_TABS = Object.freeze({ providers: 'providers', models: 'models', weights: 'weights' } as const)

/** The kinds of provider the API stores. */
const PROVIDER_KIND_LABELS: Readonly<Record<AIProviderKind, string>> = Object.freeze({ 1: 'Anthropic', 2: 'OpenAI', 3: 'Gemini', 4: 'OpenAI Compatible' })

/** The text of a provider kind for a grid cell. */
export const aiProviderKindLabel = (value: AIProviderKind): string => PROVIDER_KIND_LABELS[value]

/** The tool-chat evaluation of a model: the text and the badge colour of each status. */
const TOOL_CHAT_LABELS: Readonly<Record<AIToolChatStatus, string>> = Object.freeze({ 0: 'Untested', 1: 'Passed', 2: 'Failed' })
export const AI_TOOL_CHAT_TONES: Readonly<Record<AIToolChatStatus, 'neutral' | 'success' | 'danger'>> = Object.freeze({ 0: 'neutral', 1: 'success', 2: 'danger' })

/** The text of a tool-chat status for a grid cell. */
export const aiToolChatLabel = (value: AIToolChatStatus): string => TOOL_CHAT_LABELS[value]

/** The sizes of a model for the form select: the values are text (`0` is none); the API stores 1 Small, 2 Medium, 3 Large and null for none. */
export const AI_MODEL_SIZE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '0', label: 'None' },
  { value: '1', label: 'Small' },
  { value: '2', label: 'Medium' },
  { value: '3', label: 'Large' },
])

/** The size the form holds (`0` is none) as the API's value. */
const SIZE_TIER_BY_TEXT: Readonly<Partial<Record<string, AIModelSizeTier>>> = Object.freeze({ '1': 1, '2': 2, '3': 3 })

/** The text of a model size for a grid cell (`-` when the model is not classified). */
export const aiModelSizeLabel = (value: AIModelSizeTier | null): string => (value === null ? '-' : (AI_MODEL_SIZE_OPTIONS.find((option) => option.value === idToText(value))?.label ?? '-'))

/** A whole number of tokens for a grid cell (`-` when the model does not state one). */
export const aiTokenLimitText = (value: number | null): string => (value === null ? '-' : formatDecimal(value, 0, 0))

/** A token weight: at least two and at most four decimals. */
export const aiWeightText = (value: number): string => formatDecimal(value, 2, 4)

/** The name a weight row shows: the model, or the default row that holds the weights of every model without its own. */
export const aiWeightScopeText = (row: AITokenWeightRow): string => (row.modelId === null ? 'All Models (Default)' : joinFilled([row.providerName, row.modelName ?? row.modelCode], ' - '))

/** A provider form filled from the API record. */
export const toProviderFormValues = (row: AIProviderRow): AIProviderFormValues => ({ name: row.name, baseUrl: row.baseUrl ?? '', isActive: row.isActive })

/** The body of the provider update. */
export const toProviderInput = (id: number, v: AIProviderFormValues): AIProviderUpdateInput => ({ id, name: v.name.trim(), baseUrl: emptyToUndefined(v.baseUrl) ?? null, isActive: v.isActive })

/** A new add-provider form: nothing typed yet. */
export const emptyAIProviderAdd = (): AIProviderAddFormValues => ({ name: '', code: '', baseUrl: '' })

/** The body of the provider add. */
export const toProviderAddInput = (v: AIProviderAddFormValues): AIProviderAddInput => ({ name: v.name.trim(), code: v.code.trim(), baseUrl: v.baseUrl.trim() })

/** A new model form: for the chosen provider (none when `providerId` is `undefined`), active, with no capability and no limit set. */
export const emptyAIModel = (providerId?: number): AIModelFormValues => ({
  providerId: idToText(providerId),
  modelCode: '',
  displayName: '',
  supportsTools: false,
  supportsStreaming: false,
  supportsCaching: false,
  supportsThinking: false,
  contextWindow: '',
  maxOutputTokens: '',
  sizeTier: '0',
  isActive: true,
})

/** A model form filled from the API record. */
export const toModelFormValues = (row: AIModelRow): AIModelFormValues => ({
  providerId: idToText(row.providerId),
  modelCode: row.modelCode,
  displayName: row.displayName,
  supportsTools: row.supportsTools,
  supportsStreaming: row.supportsStreaming,
  supportsCaching: row.supportsCaching,
  supportsThinking: row.supportsThinking,
  contextWindow: valueToText(row.contextWindow),
  maxOutputTokens: valueToText(row.maxOutputTokens),
  sizeTier: idToText(row.sizeTier) || '0',
  isActive: row.isActive,
})

/** The fields an add and an update of a model share. */
const toModelSettings = (v: AIModelFormValues): AIModelSettingsInput => ({
  displayName: v.displayName.trim(),
  supportsTools: v.supportsTools,
  supportsStreaming: v.supportsStreaming,
  supportsCaching: v.supportsCaching,
  supportsThinking: v.supportsThinking,
  contextWindow: toPositiveInt(v.contextWindow) ?? null,
  maxOutputTokens: toPositiveInt(v.maxOutputTokens) ?? null,
  sizeTier: SIZE_TIER_BY_TEXT[v.sizeTier] ?? null,
  isActive: v.isActive,
})

/** The body of a model add (the provider is checked by the validator). */
export const toModelCreateInput = (v: AIModelFormValues): AIModelCreateInput => ({ ...toModelSettings(v), providerId: toPositiveInt(v.providerId) ?? 0, modelCode: v.modelCode.trim() })

/** The body of a model update. */
export const toModelUpdateInput = (id: number, v: AIModelFormValues): AIModelUpdateInput => ({ ...toModelSettings(v), id })

/** A new weight form (an add for a model): the model is chosen and nothing is typed yet. */
export const emptyAITokenWeight = (): AITokenWeightFormValues => ({ modelId: '', inputWeight: '', outputWeight: '', cacheWriteWeight: '', cacheReadWeight: '' })

/** A weight form filled from the API record. */
export const toWeightFormValues = (row: AITokenWeightRow): AITokenWeightFormValues => ({
  modelId: idToText(row.modelId),
  inputWeight: valueToText(row.inputWeight),
  outputWeight: valueToText(row.outputWeight),
  cacheWriteWeight: valueToText(row.cacheWriteWeight),
  cacheReadWeight: valueToText(row.cacheReadWeight),
})

/** The body of a weight save: the typed decimals as numbers; `modelId` is the model of the row, or null for the default row. */
export const toWeightInput = (modelId: number | null, v: AITokenWeightFormValues): AITokenWeightInput => ({
  modelId,
  inputWeight: toNumberOrUndefined(v.inputWeight) ?? 0,
  outputWeight: toNumberOrUndefined(v.outputWeight) ?? 0,
  cacheWriteWeight: toNumberOrUndefined(v.cacheWriteWeight) ?? 0,
  cacheReadWeight: toNumberOrUndefined(v.cacheReadWeight) ?? 0,
})

/** The providers as select options. */
export const providerOptions = (providers: readonly AIProviderRow[]): Option[] => providers.map((provider) => ({ value: idToText(provider.id), label: provider.name }))

/** The models as select options: the provider and the model name. */
export const modelOptions = (models: readonly AIModelRow[]): Option[] => models.map((model) => ({ value: idToText(model.id), label: joinFilled([model.providerName, model.displayName], ' - ') }))
