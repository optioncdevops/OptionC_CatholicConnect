import type { Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import { emptyToUndefined, toNumberOrUndefined } from '@app/utilities/valueConvert'
import type {
  AIKnowledgeDraftFormValues, AIKnowledgeDraftInput, AIKnowledgeField, AIKnowledgeFieldSensitivityInput, AIKnowledgeFreshnessSummary, AIKnowledgePageDetail, AIKnowledgePageFormValues, AIKnowledgePageKey,
  AIKnowledgePageUpdateInput, AIKnowledgeSensitivityFormValues, AIKnowledgeStatus, AIKnowledgeTerm, AIKnowledgeTermFormValues, AIKnowledgeTermInput,
} from '../types/AIKnowledge.types'
import { AI_KNOWLEDGE_COPY_PUBLISHED, AI_KNOWLEDGE_PORTAL_VALUES } from '../validators/AIKnowledge.validator'

/** The routes of the AI Knowledge screens: the version list, one version (its pages, glossary and changes), one page and the out of date pages; the ids travel in `location.state`. */
export const AI_KNOWLEDGE_PATHS = Object.freeze({
  list: '/ai-knowledge',
  version: '/ai-knowledge-version',
  page: '/ai-knowledge-page',
  freshness: '/ai-knowledge-freshness',
} as const)

/** The sections (tabs) of the version screen. */
export const AI_KNOWLEDGE_VERSION_TABS = Object.freeze({ pages: 'pages', glossary: 'glossary', review: 'review' } as const)

/** The sections (tabs) of the page screen. */
export const AI_KNOWLEDGE_PAGE_TABS = Object.freeze({ overview: 'overview', fields: 'fields', actions: 'actions', files: 'files', related: 'related', pack: 'pack', changes: 'changes' } as const)

/** The status of a draft, the only version that can be changed. */
export const AI_KNOWLEDGE_DRAFT_STATUS: AIKnowledgeStatus = 1

/** The names of the portals; the codes come from the validator. */
const PORTAL_LABELS: Readonly<Record<string, string>> = Object.freeze({ diocese: 'Diocese', parish: 'Parish' })

/** The portals of the portal picker. */
export const AI_KNOWLEDGE_PORTAL_OPTIONS: readonly Option[] = Object.freeze(AI_KNOWLEDGE_PORTAL_VALUES.map((value) => ({ value, label: PORTAL_LABELS[value] ?? value })))

/** The statuses of a version; the values are what the API stores. */
export const AI_KNOWLEDGE_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Draft' },
  { value: '2', label: 'Published' },
  { value: '3', label: 'Archived' },
  { value: '4', label: 'Discarded' },
])

/** The badge colour of a status: the Published version, the only one the chat reads, stands out. */
export const AI_KNOWLEDGE_STATUS_TONES: Readonly<Record<AIKnowledgeStatus, BadgeTone>> = Object.freeze({ 1: 'primary', 2: 'success', 3: 'neutral', 4: 'warning' })

/** How a new draft starts; the values are what the form keeps. */
export const AI_KNOWLEDGE_COPY_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Copy The Published Version' },
  { value: '0', label: 'Start Empty' },
])

/** The sensitivity of a field; the values are what the API stores. */
export const AI_KNOWLEDGE_SENSITIVITY_OPTIONS: readonly Option[] = Object.freeze([
  { value: '0', label: 'None' },
  { value: '1', label: 'Personal' },
  { value: '2', label: 'Sensitive' },
  { value: '3', label: 'Restricted' },
])

/** The badge colour of a sensitivity. */
export const AI_KNOWLEDGE_SENSITIVITY_TONES: Readonly<Record<number, BadgeTone>> = Object.freeze({ 0: 'neutral', 1: 'info', 2: 'warning', 3: 'danger' })

/** The badge colour of a change of the diff and of a changed line. */
export const AI_KNOWLEDGE_CHANGE_TONES: Readonly<Record<string, BadgeTone>> = Object.freeze({ Added: 'success', Changed: 'warning', Removed: 'danger' })

const labelOf = (options: readonly Option[], value: number): string => options.find((option) => option.value === String(value))?.label ?? '-'

/** The text of a status for a badge. */
export const aiKnowledgeStatusLabel = (value: AIKnowledgeStatus): string => labelOf(AI_KNOWLEDGE_STATUS_OPTIONS, value)

/** The text of a portal code. */
export const aiKnowledgePortalLabel = (value: string): string => PORTAL_LABELS[value] ?? value

/** The text of a field sensitivity. */
export const aiKnowledgeSensitivityLabel = (value: number): string => labelOf(AI_KNOWLEDGE_SENSITIVITY_OPTIONS, value)

/** The text of the kind of a page row: 0 a module, 1 a page. */
export const aiKnowledgeKindLabel = (kind: number): string => (kind === 0 ? 'Module' : 'Page')

/** The text of the right an action needs: 1 read, 2 write (the portal's access rights). */
export const aiKnowledgeRightLabel = (right: number): string => (right === 2 ? 'Write' : 'Read')

/** The text of the risk of an action: 0 low, 1 medium, 2 high. */
export const aiKnowledgeRiskLabel = (risk: number): string => (risk === 2 ? 'High' : risk === 1 ? 'Medium' : 'Low')

/** A yes or no for a grid cell. */
export const yesNo = (value: boolean): string => (value ? 'Yes' : 'No')

/** The endpoint of an action on one line (`POST /api/v1/...`); `-` when the action has none. */
export const aiKnowledgeEndpointText = (method: string | null, route: string | null): string => [method, route].filter((part) => part !== null && part !== '').join(' ') || '-'

/** The version and page ids a screen received in `location.state` (`navigate(path, { state: { versionId } })`). */
const numberFromState = (state: unknown, key: string): number | undefined => {
  if (typeof state !== 'object' || state === null || !(key in state)) return undefined
  const value = (state as Record<string, unknown>)[key]
  return typeof value === 'number' && Number.isSafeInteger(value) && value > 0 ? value : undefined
}

/** The version id a screen received in `location.state`, or `undefined` when there is none. */
export const aiKnowledgeVersionIdFromState = (state: unknown): number | undefined => numberFromState(state, 'versionId')

/** The page key (version id and page code) a screen received in `location.state`, or `undefined` when either is missing. */
export const aiKnowledgePageKeyFromState = (state: unknown): AIKnowledgePageKey | undefined => {
  const versionId = numberFromState(state, 'versionId')
  const pageCode = typeof state === 'object' && state !== null && 'pageCode' in state ? (state as Record<string, unknown>).pageCode : undefined
  return versionId !== undefined && typeof pageCode === 'string' && pageCode !== '' ? { versionId, pageCode } : undefined
}

/** The values of an empty new draft form: a draft starts as a copy of the Published version. */
export const emptyAIKnowledgeDraft = (): AIKnowledgeDraftFormValues => ({ buildLabel: '', copyPublished: AI_KNOWLEDGE_COPY_PUBLISHED })

/** The body of a new draft for `portalCode`. */
export const toDraftInput = (portalCode: string, values: AIKnowledgeDraftFormValues): AIKnowledgeDraftInput => ({
  portalCode,
  buildLabel: emptyToUndefined(values.buildLabel) ?? null,
  copyPublished: values.copyPublished === AI_KNOWLEDGE_COPY_PUBLISHED,
})

/** The page text form values of a page. */
export const toPageFormValues = (page: AIKnowledgePageDetail): AIKnowledgePageFormValues => ({ titleEs: page.titleEs, purposeEn: page.purposeEn ?? '', purposeEs: page.purposeEs ?? '' })

/** The body of the page text update. */
export const toPageUpdateInput = (key: AIKnowledgePageKey, values: AIKnowledgePageFormValues): AIKnowledgePageUpdateInput => ({
  ...key,
  titleEs: values.titleEs.trim(),
  purposeEn: emptyToUndefined(values.purposeEn) ?? null,
  purposeEs: emptyToUndefined(values.purposeEs) ?? null,
})

/** The sensitivity form values of a field. */
export const toSensitivityFormValues = (field: AIKnowledgeField): AIKnowledgeSensitivityFormValues => ({ sensitivity: String(field.sensitivity) })

/** The body of the sensitivity update of one field. */
export const toSensitivityInput = (key: AIKnowledgePageKey, fieldCode: string, values: AIKnowledgeSensitivityFormValues): AIKnowledgeFieldSensitivityInput => ({
  ...key,
  fieldCode,
  sensitivity: toNumberOrUndefined(values.sensitivity) ?? 0,
})

/** The values of an empty term form. */
export const emptyAIKnowledgeTerm = (): AIKnowledgeTermFormValues => ({ termEn: '', termEs: '', meaningEn: '', meaningEs: '', synonyms: '' })

/** The term form values of a stored term. */
export const toTermFormValues = (term: AIKnowledgeTerm): AIKnowledgeTermFormValues => ({
  termEn: term.termEn,
  termEs: term.termEs,
  meaningEn: term.meaningEn ?? '',
  meaningEs: term.meaningEs ?? '',
  synonyms: term.synonyms ?? '',
})

/** The body of a term save into the draft `versionId`. */
export const toTermInput = (versionId: number, values: AIKnowledgeTermFormValues): AIKnowledgeTermInput => ({
  versionId,
  termEn: values.termEn.trim(),
  termEs: values.termEs.trim(),
  meaningEn: emptyToUndefined(values.meaningEn) ?? null,
  meaningEs: emptyToUndefined(values.meaningEs) ?? null,
  synonyms: emptyToUndefined(values.synonyms) ?? null,
})

/** The kinds of an out of date page, the filter of the freshness list; the values are what the API stores. */
export const AI_KNOWLEDGE_FRESHNESS_KIND_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Uncovered' },
  { value: '2', label: 'Orphaned' },
  { value: '3', label: 'Thin' },
])

/** The badge colour of the kind of an out of date page: a page the chat does not know is the most serious. */
export const AI_KNOWLEDGE_FRESHNESS_KIND_TONES: Readonly<Record<number, BadgeTone>> = Object.freeze({ 1: 'danger', 2: 'warning', 3: 'info' })

/** The one-line hint under the freshness strip and the out of date list: what to do about a stale catalog. */
export const AI_KNOWLEDGE_FRESHNESS_HINT = 'Run the knowledge extractor, review the draft, then publish.'

/** The counts of one portal on one line: the pages not covered, the orphaned and the thin pages and the FAQ entries to review. */
export const aiKnowledgeFreshnessText = (row: AIKnowledgeFreshnessSummary): string =>
  `${formatInteger(row.uncoveredCount)} Pages Not Covered, ${formatInteger(row.orphanedCount)} Orphaned, ${formatInteger(row.thinCount)} Thin, ${formatInteger(row.faqNeedsReviewCount)} FAQ Entries Need Review`
