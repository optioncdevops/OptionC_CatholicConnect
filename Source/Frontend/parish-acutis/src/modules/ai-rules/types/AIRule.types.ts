import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the rule list: the shared paging fields and the optional filters (omitted = no filter). The search matches the start of the rule code. */
export interface AIRuleListQuery extends PageQuery {
  category?: string
  effect?: string
  subject?: string
  portalScope?: string
  isActive?: boolean
  isLocked?: boolean
}

/** A row of the rule list (`AIRule/GetAIRuleList`); the user messages are only in the detail. Dates are UTC times without `Z`. */
export interface AIRuleRow {
  id: number
  code: string
  category: string
  effect: string
  subject: string
  portalScope: string | null
  appliesToVerb: string | null
  appliesToChange: boolean
  appliesToDestructive: boolean
  minSensitivity: number | null
  instructionEn: string
  isSpanishReviewed: boolean
  isLocked: boolean
  isActive: boolean
  version: number
  updatedAt: string | null
}

/** One rule (`AIRule/GetAIRuleById`): the list row and the messages the user sees when the rule stops a step. */
export interface AIRule extends AIRuleRow {
  messageEn: string | null
  messageEs: string | null
  createdBy: number | null
  createdAt: string
  updatedBy: number | null
}

/** The query of the history of one rule. */
export interface AIRuleHistoryQuery extends PageQuery {
  id: number
}

/** An event of the history of a rule (`AIRule/GetAIRuleHistoryList`); the before and after texts are the JSON the API stored. */
export interface AIRuleHistoryRow {
  id: number
  eventType: string
  beforeJson: string | null
  afterJson: string | null
  changedBy: number | null
  changedAt: string
}

/** The rules pack the chat reads (`AIRule/GetAIRulesPack`): the exact text, its size and the version of the configuration it was built from. */
export interface AIRulesPack {
  ruleCount: number
  packText: string
  packTokenEstimate: number
  legendText: string
  configVersion: number
}

/** The query of the rules pack: the portal whose pack is shown (omitted = the rules of every portal). */
export interface AIRulesPackQuery {
  portalScope?: string
}

/** The fields an add and an update of a rule share (`AIRuleBaseDTO`). */
export interface AIRuleBaseInput {
  category: string
  effect: string
  subject: string
  portalScope: string | null
  appliesToVerb: string | null
  appliesToChange: boolean
  appliesToDestructive: boolean
  minSensitivity: number | null
  instructionEn: string
  messageEn: string | null
  messageEs: string | null
}

/** The body of an add (`AIRule/SaveAIRule`). */
export interface AIRuleCreateInput extends AIRuleBaseInput {
  code: string
  isActive: boolean
}

/** The body of an update (`AIRule/UpdateAIRule`); the code never changes. */
export interface AIRuleUpdateInput extends AIRuleBaseInput {
  id: number
}

/** The body of an activate or deactivate (`AIRule/UpdateAIRuleStatus`). */
export interface AIRuleStatusInput {
  id: number
  isActive: boolean
}

/** The values of the rule form; select and number fields keep text, an empty text is "not set". */
export interface AIRuleFormValues {
  code: string
  category: string
  effect: string
  subject: string
  portalScope: string
  appliesToVerb: string
  appliesToChange: boolean
  appliesToDestructive: boolean
  minSensitivity: string
  instructionEn: string
  messageEn: string
  messageEs: string
  isActive: boolean
}
