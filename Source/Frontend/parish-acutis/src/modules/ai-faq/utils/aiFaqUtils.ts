import type { Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, flagToBoolean, toPositiveInt } from '@app/utilities/valueConvert'
import type { AIFaq, AIFaqCreateInput, AIFaqFormValues, AIFaqListQuery, AIFaqUpdateInput, AIQuestionListQuery } from '../types/AIFaq.types'
import { AI_FAQ_DEFAULT_TOKEN_ESTIMATE, AI_FAQ_PORTAL_VALUES, AI_FAQ_STATUS } from '../validators/AIFaq.validator'

/** The routes of the AI FAQ screens: the list, the add and edit form (the id of an edit travels in `location.state`) and the Top Questions list (the same menu page, feature 26). */
export const AI_FAQ_PATHS = Object.freeze({
  list: '/ai-faq',
  add: '/add-ai-faq',
  edit: '/edit-ai-faq',
  questions: '/ai-questions',
} as const)

/** The names of the portals; the codes come from the validator. */
const PORTAL_LABELS: Readonly<Record<string, string>> = Object.freeze({ diocese: 'Diocese', parish: 'Parish' })

/** The portals of the portal pickers and filters. */
export const AI_FAQ_PORTAL_OPTIONS: readonly Option[] = Object.freeze(AI_FAQ_PORTAL_VALUES.map((value) => ({ value, label: PORTAL_LABELS[value] ?? value })))

/** The languages of an entry; the values are what the API stores. */
export const AI_FAQ_LANGUAGE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'en', label: 'English' },
  { value: 'es', label: 'Spanish' },
])

/** The statuses of an entry; the values are text because a select keeps text. */
export const AI_FAQ_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: String(AI_FAQ_STATUS.draft), label: 'Draft' },
  { value: String(AI_FAQ_STATUS.active), label: 'Active' },
  { value: String(AI_FAQ_STATUS.needsReview), label: 'Needs Review' },
  { value: String(AI_FAQ_STATUS.retired), label: 'Retired' },
])

/** The answers of a yes or no filter; the values are text because a select keeps text. */
export const AI_FAQ_YES_NO_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Yes' },
  { value: '0', label: 'No' },
])

/** The badge colour of a status. */
export const AI_FAQ_STATUS_TONES: Readonly<Record<number, BadgeTone>> = Object.freeze({
  [AI_FAQ_STATUS.draft]: 'info',
  [AI_FAQ_STATUS.active]: 'success',
  [AI_FAQ_STATUS.needsReview]: 'warning',
  [AI_FAQ_STATUS.retired]: 'neutral',
})

/** The text of a stored value for a grid cell: its label, or the value itself when it is not in the list. */
const labelOf = (options: readonly Option[], value: string): string => options.find((option) => option.value === value)?.label ?? value

/** The text of a portal code. */
export const aiFaqPortalLabel = (value: string): string => PORTAL_LABELS[value] ?? value

/** The text of a language code. */
export const aiFaqLanguageLabel = (value: string): string => labelOf(AI_FAQ_LANGUAGE_OPTIONS, value)

/** The text of a status number. */
export const aiFaqStatusLabel = (value: number): string => labelOf(AI_FAQ_STATUS_OPTIONS, String(value))

/** The page of an entry or a question for a grid cell: a route, or every page when the entry has none. */
export const aiFaqPageLabel = (routePath: string | null): string => routePath ?? 'All Pages'

/** The filters of the FAQ list; a cleared select is `null`. */
export interface AIFaqFilters {
  portalCode: string | null
  language: string | null
  status: string | null
  needsReview: string | null
}

/** The query of the FAQ list from the filters (a cleared filter is left out). */
export const toFaqFilterQuery = (filters: AIFaqFilters): Pick<AIFaqListQuery, 'portalCode' | 'language' | 'status' | 'needsReview'> => ({
  portalCode: filters.portalCode ?? undefined,
  language: filters.language ?? undefined,
  status: toPositiveInt(filters.status),
  needsReview: filters.needsReview === null ? undefined : flagToBoolean(filters.needsReview),
})

/** The filters of the top questions list: two selects and two switches. */
export interface AIQuestionFilters {
  portalCode: string | null
  language: string | null
  notPromoted: boolean
  includeDismissed: boolean
}

/** The query of the top questions list from the filters (a switch that is off is left out). */
export const toQuestionFilterQuery = (filters: AIQuestionFilters): Pick<AIQuestionListQuery, 'portalCode' | 'language' | 'notPromoted' | 'includeDismissed'> => ({
  portalCode: filters.portalCode ?? undefined,
  language: filters.language ?? undefined,
  notPromoted: filters.notPromoted ? true : undefined,
  includeDismissed: filters.includeDismissed ? true : undefined,
})

/** The id a screen of this module received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const aiFaqIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state
  return typeof id === 'number' && Number.isSafeInteger(id) && id > 0 ? id : undefined
}

/** The values of an empty form: the first portal and English, with the default token estimate. */
export const emptyAIFaq = (): AIFaqFormValues => ({
  portalCode: '',
  routePath: '',
  language: 'en',
  questionText: '',
  answerText: '',
  estimatedTokensSaved: AI_FAQ_DEFAULT_TOKEN_ESTIMATE,
  phrases: [],
})

/** The form values of a stored entry; the canonical phrasing is the question itself, so only the others are listed. */
export const toFormValues = (faq: AIFaq): AIFaqFormValues => ({
  portalCode: faq.portalCode,
  routePath: faq.routePath ?? '',
  language: faq.language,
  questionText: faq.questionText,
  answerText: faq.answerText,
  estimatedTokensSaved: faq.estimatedTokensSaved ?? undefined,
  phrases: faq.phrases.filter((phrase) => !phrase.isCanonical).map((phrase) => ({ text: phrase.phraseText })),
})

/** The fields an add and an update share, from the form values (an empty optional field is sent as `null`, a blank phrase is left out). */
const toBaseInput = (values: AIFaqFormValues) => ({
  routePath: emptyToUndefined(values.routePath) ?? null,
  language: values.language,
  questionText: values.questionText.trim(),
  answerText: values.answerText.trim(),
  estimatedTokensSaved: values.estimatedTokensSaved ?? null,
  phrases: values.phrases.map((phrase) => phrase.text.trim()).filter((text) => text !== ''),
})

/** The body of an add. */
export const toCreateInput = (values: AIFaqFormValues): AIFaqCreateInput => ({ ...toBaseInput(values), portalCode: values.portalCode })

/** The body of an update of the entry `id`. */
export const toUpdateInput = (id: number, values: AIFaqFormValues): AIFaqUpdateInput => ({ ...toBaseInput(values), id })
