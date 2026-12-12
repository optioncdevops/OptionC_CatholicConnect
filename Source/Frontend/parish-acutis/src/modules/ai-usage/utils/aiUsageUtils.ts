import type { Option } from '@app/components/formControls'
import { monthStartIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { idToText, joinFilled } from '@app/utilities/valueConvert'
import type { AIAccountOption, AIModelOption, AIUsageRange } from '../types/AIUsage.types'

/** The route of the AI Usage screen (one page; its sections are tabs). */
export const AI_USAGE_PATHS = Object.freeze({ list: '/ai-usage' } as const)

/** The sections (tabs) of the screen. */
export const AI_USAGE_TABS = Object.freeze({ summary: 'summary', detail: 'detail' } as const)

/** The outcomes of a request the detail filters by; the values are what the API stores. */
export const AI_USAGE_OUTCOME_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Succeeded' },
  { value: '2', label: 'Error' },
  { value: '3', label: 'Blocked' },
])

/** The badge colour of an outcome. */
export const AI_USAGE_OUTCOME_TONES: Readonly<Record<number, 'success' | 'danger' | 'warning'>> = Object.freeze({ 1: 'success', 2: 'danger', 3: 'warning' })

const labelOf = (options: readonly Option[], value: string | number | null | undefined): string => options.find((option) => option.value === String(value))?.label ?? '-'

/** The text of an outcome for a grid cell. */
export const aiUsageOutcomeLabel = (value: number): string => labelOf(AI_USAGE_OUTCOME_OPTIONS, value)

/** The text of the kind of a customer for a grid cell (1 diocese, 2 parish). */
export const aiUsageTenantLabel = (value: number | null): string => (value === 1 ? 'Diocese' : value === 2 ? 'Parish' : '-')

/** The text of the key a request used (1 platform key, 2 the customer's own key). */
export const aiUsageKeySourceLabel = (value: number | null): string => (value === 1 ? 'Platform' : value === 2 ? 'Client' : '-')

/** The text of where a request was answered (1 the model, 2 the FAQ, which costs no tokens). */
export const aiUsageSourceLabel = (value: number): string => (value === 2 ? 'FAQ' : 'Model')

/** The starting range of the usage summary: the first day of this month to today. */
export const defaultUsageRange = (): Required<AIUsageRange> => {
  const today = todayIsoDate()
  return { dateFrom: monthStartIsoDate(today), dateTo: today }
}

/** The customers as select options. */
export const accountOptions = (accounts: readonly AIAccountOption[]): Option[] => accounts.map((account) => ({ value: idToText(account.id), label: account.tenantName }))

/** The models as select options: the provider and the model name. */
export const modelOptions = (models: readonly AIModelOption[]): Option[] => models.map((model) => ({ value: idToText(model.id), label: joinFilled([model.providerName, model.displayName], ' - ') }))
