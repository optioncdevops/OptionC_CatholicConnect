import type { DateRange, Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { flagToBoolean, toPositiveInt } from '@app/utilities/valueConvert'
import type { AIFeedbackListQuery, AIFeedbackScopeQuery } from '../types/AIFeedback.types'

/** The route of the AI Feedback screen (menu "AI Feedback": one page; its sections are tabs). */
export const AI_FEEDBACK_PATHS = Object.freeze({ list: '/ai-feedback' } as const)

/**
 * The FAQ edit page of the AI FAQ module (`/edit-ai-faq`, the entry id travels in `location.state`) and the menu page whose right guards it (`/ai-faq`). A module never imports another module, so the
 * two routes are named here; the AI FAQ page owns them.
 */
export const AI_FEEDBACK_FAQ_PATHS = Object.freeze({ page: '/ai-faq', edit: '/edit-ai-faq' } as const)

/** The sections (tabs) of the screen. */
export const AI_FEEDBACK_TABS = Object.freeze({ ratings: 'ratings', learning: 'learning' } as const)

/** How many days back the screen starts (today included). */
const DEFAULT_RANGE_DAYS = 30

/** The kinds of customer; the values are what the API stores, as text because a select keeps text. */
export const AI_FEEDBACK_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Diocese' },
  { value: '2', label: 'Parish' },
])

/** The portals of the AI assistant; the values are the portal codes of the API (the same as the AI FAQ and AI Security screens). */
export const AI_FEEDBACK_PORTAL_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'diocese', label: 'Diocese' },
  { value: 'parish', label: 'Parish' },
])

/** The ratings of the rating filter; the values are what the API stores (1 thumbs up, 2 thumbs down). */
export const AI_FEEDBACK_RATING_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Thumbs Up' },
  { value: '2', label: 'Thumbs Down' },
])

/** The comment filter: only the ratings that carry a comment (a cleared select shows every rating). */
export const AI_FEEDBACK_COMMENT_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'With Comment' },
])

/** The learning statuses of the status filter; the values are what the API reads. */
export const AI_FEEDBACK_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Learned As FAQ' },
  { value: '2', label: 'Blocked By Thumbs Down' },
  { value: '3', label: 'Waiting' },
])

/** The short names of the learning statuses for a grid cell. */
const STATUS_LABELS: Readonly<Record<number, string>> = Object.freeze({ 1: 'Learned As FAQ', 2: 'Blocked', 3: 'Waiting' })

/** The badge colour of a learning status. */
export const AI_FEEDBACK_STATUS_TONES: Readonly<Record<number, BadgeTone>> = Object.freeze({ 1: 'success', 2: 'danger', 3: 'info' })

/** The badge colour of a rating (1 thumbs up, 2 thumbs down). */
export const AI_FEEDBACK_RATING_TONES: Readonly<Record<number, BadgeTone>> = Object.freeze({ 1: 'success', 2: 'danger' })

/** The names of the languages of a question; a code that is not here shows as it is. */
const LANGUAGE_LABELS: Readonly<Record<string, string>> = Object.freeze({ en: 'English', es: 'Spanish' })

/** The text of the kind of a customer for a grid cell (1 diocese, 2 parish). */
export const aiFeedbackTenantLabel = (value: number | null): string => (value === 1 ? 'Diocese' : value === 2 ? 'Parish' : '-')

/** The text of a portal code. */
export const aiFeedbackPortalLabel = (value: string): string => AI_FEEDBACK_PORTAL_OPTIONS.find((option) => option.value === value)?.label ?? value

/** The text of a language code. */
export const aiFeedbackLanguageLabel = (value: string): string => LANGUAGE_LABELS[value] ?? value

/** The text of a rating (1 thumbs up, 2 thumbs down). */
export const aiFeedbackRatingLabel = (value: number): string => (value === 1 ? 'Thumbs Up' : value === 2 ? 'Thumbs Down' : '-')

/** The text of where an answer came from (1 the model, 2 the FAQ, which costs no tokens). */
export const aiFeedbackSourceLabel = (value: number): string => (value === 2 ? 'FAQ' : 'AI Model')

/** The text of a learning status. */
export const aiFeedbackStatusLabel = (value: number): string => STATUS_LABELS[value] ?? '-'

/** The page of a rating or a question for a grid cell: a route, or `-` when there is none. */
export const aiFeedbackPageLabel = (routePath: string | null): string => routePath ?? '-'

/** The filters the screen shares across its figures and tabs; a cleared select is `null`. */
export interface AIFeedbackFilters {
  range: DateRange
  tenantType: string | null
  portal: string | null
}

/** The filters before the person picks any: the last 30 days, every customer type and portal. */
export const defaultFeedbackFilters = (): AIFeedbackFilters => {
  const today = todayIsoDate()
  return { range: { from: shiftIsoDate(today, 0, 1 - DEFAULT_RANGE_DAYS), to: today }, tenantType: null, portal: null }
}

/** The filters as the scope query of the summary and the ratings list (a cleared filter is left out). */
export const toFeedbackScopeQuery = (filters: AIFeedbackFilters): AIFeedbackScopeQuery => ({
  dateFrom: filters.range.from,
  dateTo: filters.range.to,
  tenantType: toPositiveInt(filters.tenantType),
  portal: filters.portal ?? undefined,
})

/** The filters of the Ratings tab (a cleared select is `null`). */
export interface AIFeedbackRatingFilters {
  rating: string | null
  withComment: string | null
}

/** The filters of the Ratings tab as the query fields (a cleared filter is left out; "With Comment" sends `true`). */
export const toFeedbackRatingQuery = (filters: AIFeedbackRatingFilters): Pick<AIFeedbackListQuery, 'rating' | 'withComment'> => ({
  rating: toPositiveInt(filters.rating),
  withComment: filters.withComment !== null && flagToBoolean(filters.withComment) ? true : undefined,
})
