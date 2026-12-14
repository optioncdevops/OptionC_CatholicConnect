import type { Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, flagToBoolean, joinFilled, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { AIRule, AIRuleCreateInput, AIRuleFormValues, AIRuleListQuery, AIRuleRow, AIRuleUpdateInput } from '../types/AIRule.types'

/** The routes of the AI Rules screens: the list (with the Rules Pack Preview tab), and the add and edit form (the id of an edit travels in `location.state`). */
export const AI_RULE_PATHS = Object.freeze({
  list: '/ai-rules',
  add: '/add-ai-rule',
  edit: '/edit-ai-rule',
} as const)

/** The sections (tabs) of the list screen. */
export const AI_RULE_TABS = Object.freeze({ rules: 'rules', pack: 'pack' } as const)

/** The categories of a rule; the values are what the API stores. */
export const AI_RULE_CATEGORY_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'DataIsolation', label: 'Data Isolation' },
  { value: 'Destructive', label: 'Destructive' },
  { value: 'Privacy', label: 'Privacy' },
  { value: 'Secrets', label: 'Secrets' },
  { value: 'Rights', label: 'Rights' },
  { value: 'Confirmation', label: 'Confirmation' },
  { value: 'Scope', label: 'Scope' },
  { value: 'Tone', label: 'Tone' },
])

/** What a rule does when it applies; the values are what the API stores. */
export const AI_RULE_EFFECT_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'Deny', label: 'Deny' },
  { value: 'RequireConfirmation', label: 'Require Confirmation' },
  { value: 'Mask', label: 'Mask' },
  { value: 'Refuse', label: 'Refuse' },
  { value: 'Advise', label: 'Advise' },
])

/** What a rule is about; the values are what the API stores. */
export const AI_RULE_SUBJECT_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'Action', label: 'Action' },
  { value: 'Data', label: 'Data' },
  { value: 'Tenant', label: 'Tenant' },
  { value: 'Secret', label: 'Secret' },
  { value: 'Config', label: 'Config' },
  { value: 'Catalog', label: 'Catalog' },
  { value: 'Account', label: 'Account' },
  { value: 'Style', label: 'Style' },
  { value: 'Topic', label: 'Topic' },
])

/** The portals a rule may be limited to; the values are what the API stores (an empty value means every portal). */
export const AI_RULE_PORTAL_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'diocese', label: 'Diocese' },
  { value: 'parish', label: 'Parish' },
  { value: 'event', label: 'Event' },
  { value: 'congregation', label: 'Congregation' },
  { value: 'donor', label: 'Donor' },
  { value: 'seminary', label: 'Seminary' },
])

/** The verbs a rule may apply to; the values are what the API stores. */
export const AI_RULE_VERB_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'read', label: 'Read' },
  { value: 'create', label: 'Create' },
  { value: 'update', label: 'Update' },
  { value: 'delete', label: 'Delete' },
  { value: 'approve', label: 'Approve' },
  { value: 'other', label: 'Other' },
])

/** The sensitivity of a field of the knowledge catalog; the values are what the API stores. */
export const AI_RULE_SENSITIVITY_OPTIONS: readonly Option[] = Object.freeze([
  { value: '0', label: 'None' },
  { value: '1', label: 'Personal' },
  { value: '2', label: 'Sensitive' },
  { value: '3', label: 'Restricted' },
])

/** The answers of a yes or no filter; the values are text because a select keeps text. */
export const AI_RULE_YES_NO_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Yes' },
  { value: '0', label: 'No' },
])

/** The badge colour of an effect. */
export const AI_RULE_EFFECT_TONES: Readonly<Record<string, BadgeTone>> = Object.freeze({ Deny: 'danger', RequireConfirmation: 'warning', Mask: 'info', Refuse: 'danger', Advise: 'neutral' })

/** The text of a stored value for a grid cell: its label, or the value itself when it is not in the list. */
const labelOf = (options: readonly Option[], value: string | null): string => (value === null ? '-' : (options.find((option) => option.value === value)?.label ?? value))

/** The text of a category for a grid cell. */
export const aiRuleCategoryLabel = (value: string): string => labelOf(AI_RULE_CATEGORY_OPTIONS, value)

/** The text of an effect for a grid cell. */
export const aiRuleEffectLabel = (value: string): string => labelOf(AI_RULE_EFFECT_OPTIONS, value)

/** The text of a portal scope for a grid cell; no scope means every portal. */
export const aiRulePortalLabel = (value: string | null): string => (value === null ? 'All Portals' : labelOf(AI_RULE_PORTAL_OPTIONS, value))

/** The text of a verb for a grid cell. */
export const aiRuleVerbLabel = (value: string | null): string => labelOf(AI_RULE_VERB_OPTIONS, value)

/** The text of a sensitivity number for a grid cell. */
export const aiRuleSensitivityLabel = (value: number | null): string => labelOf(AI_RULE_SENSITIVITY_OPTIONS, value === null ? null : String(value))

/** What a rule applies to on one line (the verb, changes, destructive steps and the least sensitivity); `-` when it applies to everything. */
export const aiRuleAppliesToText = (rule: Pick<AIRuleRow, 'appliesToVerb' | 'appliesToChange' | 'appliesToDestructive' | 'minSensitivity'>): string =>
  joinFilled([
    rule.appliesToVerb === null ? null : aiRuleVerbLabel(rule.appliesToVerb),
    rule.appliesToChange ? 'Changes' : null,
    rule.appliesToDestructive ? 'Destructive Steps' : null,
    rule.minSensitivity === null ? null : `${aiRuleSensitivityLabel(rule.minSensitivity)} And Above`,
  ])

/** A yes or no filter value (`'1'`, `'0'`, or `null` for no filter) as the flag the API takes; `undefined` when there is no filter. */
export const filterFlag = (value: string | null): boolean | undefined => (value === null ? undefined : flagToBoolean(value))

/** The filters of the rule list as the API's query (a cleared filter is left out). */
export interface AIRuleFilters {
  category: string | null
  effect: string | null
  subject: string | null
  portalScope: string | null
  isActive: string | null
  isLocked: string | null
}

/** The query of the rule list from the table state and the filters. */
export const toRuleFilterQuery = (filters: AIRuleFilters): Pick<AIRuleListQuery, 'category' | 'effect' | 'subject' | 'portalScope' | 'isActive' | 'isLocked'> => ({
  category: filters.category ?? undefined,
  effect: filters.effect ?? undefined,
  subject: filters.subject ?? undefined,
  portalScope: filters.portalScope ?? undefined,
  isActive: filterFlag(filters.isActive),
  isLocked: filterFlag(filters.isLocked),
})

/** The id a screen of this module received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const aiRuleIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** The values of an empty form: a new rule starts active. */
export const emptyAIRule = (): AIRuleFormValues => ({
  code: '',
  category: '',
  effect: '',
  subject: '',
  portalScope: '',
  appliesToVerb: '',
  appliesToChange: false,
  appliesToDestructive: false,
  minSensitivity: '',
  instructionEn: '',
  messageEn: '',
  messageEs: '',
  isActive: true,
})

/** The form values of a stored rule. */
export const toFormValues = (rule: AIRule): AIRuleFormValues => ({
  code: rule.code,
  category: rule.category,
  effect: rule.effect,
  subject: rule.subject,
  portalScope: rule.portalScope ?? '',
  appliesToVerb: rule.appliesToVerb ?? '',
  appliesToChange: rule.appliesToChange,
  appliesToDestructive: rule.appliesToDestructive,
  minSensitivity: rule.minSensitivity === null ? '' : String(rule.minSensitivity),
  instructionEn: rule.instructionEn,
  messageEn: rule.messageEn ?? '',
  messageEs: rule.messageEs ?? '',
  isActive: rule.isActive,
})

/** The fields an add and an update share, from the form values (an empty optional field is sent as `null`). */
const toBaseInput = (values: AIRuleFormValues) => ({
  category: values.category,
  effect: values.effect,
  subject: values.subject,
  portalScope: emptyToUndefined(values.portalScope) ?? null,
  appliesToVerb: emptyToUndefined(values.appliesToVerb) ?? null,
  appliesToChange: values.appliesToChange,
  appliesToDestructive: values.appliesToDestructive,
  minSensitivity: toNumberOrUndefined(values.minSensitivity) ?? null,
  instructionEn: values.instructionEn.trim(),
  messageEn: emptyToUndefined(values.messageEn) ?? null,
  messageEs: emptyToUndefined(values.messageEs) ?? null,
})

/** The body of an add. */
export const toCreateInput = (values: AIRuleFormValues): AIRuleCreateInput => ({ ...toBaseInput(values), code: values.code.trim(), isActive: values.isActive })

/** The body of an update of the rule `id`. */
export const toUpdateInput = (id: number, values: AIRuleFormValues): AIRuleUpdateInput => ({ ...toBaseInput(values), id })
