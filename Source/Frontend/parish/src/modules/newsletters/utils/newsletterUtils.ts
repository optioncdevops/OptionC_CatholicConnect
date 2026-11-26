import type { TableState } from '@app/components/dataTable'
import { formatDate, isoDatePart, isoYear, localToUtcInstant, todayIsoDate, utcInstantToLocal } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  NewsletterDetail, NewsletterFile, NewsletterFilters, NewsletterFormValues, NewsletterInput, NewsletterLookup, NewsletterQuery, NewsletterUpdateInput,
} from '../types/Newsletter.types'
import { NEWSLETTER_FILE_KIND, NEWSLETTER_SOURCE_TYPE, NEWSLETTER_STATUS, NEWSLETTER_STATUS_OPTIONS, NEWSLETTER_YEAR_COUNT } from '../validators/Newsletter.validator'

/** The Newsletter list (menu feature Newsletters): the route path the access rights are read for. */
export const NEWSLETTERS_PATH = '/newsletters'

/** The id the edit and view screens received in `location.state` (`{ id }`), or `undefined`. */
export const newsletterIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The filters of a new list: every newsletter of both sources. */
export const INITIAL_NEWSLETTER_FILTERS: NewsletterFilters = Object.freeze({ publicationId: '', year: '', status: '', featured: '', source: '0' })

/** The filters of the list's More Filters drawer; the others stay above the table. */
export const NEWSLETTER_MORE_FILTER_KEYS = Object.freeze(['year', 'featured'] as const)

/** How many More Filters differ from their defaults (the count on the More Filters button). */
export const countMoreNewsletterFilters = (filters: NewsletterFilters): number => NEWSLETTER_MORE_FILTER_KEYS.filter((key) => filters[key] !== INITIAL_NEWSLETTER_FILTERS[key]).length

/** The filters with the More Filters back at their defaults; the filters above the table are kept. */
export const clearMoreNewsletterFilters = (filters: NewsletterFilters): NewsletterFilters =>
  NEWSLETTER_MORE_FILTER_KEYS.reduce<NewsletterFilters>((next, key) => ({ ...next, [key]: INITIAL_NEWSLETTER_FILTERS[key] }), filters)

/** The query of the grid: the table state and the filters. */
export const toNewsletterQuery = (filters: NewsletterFilters, state: TableState): NewsletterQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  publicationId: toPositiveInt(filters.publicationId),
  year: toPositiveInt(filters.year),
  status: toPositiveInt(filters.status),
  isFeatured: filters.featured === '' ? undefined : filters.featured === 'true',
  source: toNumberOrUndefined(filters.source) ?? 0,
})

/** The query of the Current Issues strip: the published current issue of each publication, latest first (one per publication and owner, so one page holds them). */
export const CURRENT_ISSUES_QUERY: NewsletterQuery = Object.freeze({
  pageNumber: 1, pageSize: 100, sortBy: 'issueDate', sortDescending: true, isCurrent: true, status: toPositiveInt(NEWSLETTER_STATUS.published),
})

/** The options of a lookup select. */
export const lookupOptions = (items: NewsletterLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The options of the Year filter: the current year and the years before it, latest first. */
export const newsletterYearOptions = () => {
  const current = isoYear(todayIsoDate()) ?? 0
  return Array.from({ length: NEWSLETTER_YEAR_COUNT }, (_, index) => intToText(current - index)).filter((year) => year !== '').map((year) => ({ value: year, label: year }))
}

/** Whether a newsletter is an external link (else an uploaded file). */
export const isLinkNewsletter = (sourceType: number): boolean => intToText(sourceType) === NEWSLETTER_SOURCE_TYPE.link

/** The word of a status (`Draft`, `Published`, `Archived`), or `-`. */
export const newsletterStatusName = (status: number): string => NEWSLETTER_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? '-'

/** Whether the stored status is Published (a published file newsletter keeps its file: it can be replaced, not removed). */
export const isPublishedNewsletter = (status: number): boolean => idToText(status) === NEWSLETTER_STATUS.published

/** The badge tone of a status. */
export const newsletterStatusTone = (status: number): 'success' | 'neutral' | 'warning' => {
  const value = idToText(status)
  if (value === NEWSLETTER_STATUS.published) return 'success'
  if (value === NEWSLETTER_STATUS.archived) return 'warning'
  return 'neutral'
}

/** The issue line of a newsletter: `Summer/Fall 2026 | 11/23/2026`, or the date alone. */
export const newsletterIssueText = (issuePeriod: string | null, issueDate: string): string => joinFilled([issuePeriod, formatDate(issueDate)], ' | ')

/** The issue file of a newsletter (kind 2), when there is one. */
export const issueFileOf = (files: NewsletterFile[]): NewsletterFile | undefined => files.find((file) => file.kind === NEWSLETTER_FILE_KIND.issueFile)

/** A new form: a file newsletter, a draft, not current, not featured, every role. */
export const emptyNewsletter = (): NewsletterFormValues => ({
  publicationId: '', title: '', issuePeriod: '', issueDate: '', shortDescription: '', sourceType: NEWSLETTER_SOURCE_TYPE.file, externalUrl: '', isCurrent: false,
  status: NEWSLETTER_STATUS.draft, publishAt: '', expiresAt: '', isFeatured: false, roleIds: [],
})

/** Fills the edit form from the API answer. */
export const toNewsletterFormValues = (detail: NewsletterDetail): NewsletterFormValues => {
  const { item } = detail
  return {
    publicationId: idToText(item.publicationId),
    title: item.title,
    issuePeriod: item.issuePeriod ?? '',
    issueDate: isoDatePart(item.issueDate),
    shortDescription: item.shortDescription ?? '',
    sourceType: idToText(item.sourceType) || NEWSLETTER_SOURCE_TYPE.file,
    externalUrl: item.externalUrl ?? '',
    isCurrent: item.isCurrent,
    status: idToText(item.status),
    publishAt: utcInstantToLocal(item.publishAt),
    expiresAt: utcInstantToLocal(item.expiresAt),
    isFeatured: item.isFeatured,
    roleIds: detail.roles.map((role) => idToText(role.id)),
  }
}

/** An optional text as the API reads it: trimmed, or null when blank. */
const textOrNull = (value: string): string | null => emptyToUndefined(value) ?? null

/** The JSON body of an add. The external link is null for a file newsletter (the form hides it). A parish newsletter never targets parishes (the Parish API ignores both fields). */
export const toNewsletterInput = (v: NewsletterFormValues): NewsletterInput => ({
  publicationId: toPositiveInt(v.publicationId) ?? 0,
  title: v.title.trim(),
  issuePeriod: textOrNull(v.issuePeriod),
  issueDate: v.issueDate,
  shortDescription: textOrNull(v.shortDescription),
  sourceType: toPositiveInt(v.sourceType) ?? 0,
  externalUrl: v.sourceType === NEWSLETTER_SOURCE_TYPE.link ? textOrNull(v.externalUrl) : null,
  isCurrent: v.isCurrent,
  status: toPositiveInt(v.status) ?? 0,
  publishAt: localToUtcInstant(v.publishAt) ?? '',
  expiresAt: localToUtcInstant(v.expiresAt) ?? null,
  isFeatured: v.isFeatured,
  allParishes: false,
  parishIds: [],
  roleIds: v.roleIds.map((role) => toPositiveInt(role)).filter((role): role is number => role !== undefined),
})

/** The JSON body of an update. */
export const toNewsletterUpdateInput = (id: number, v: NewsletterFormValues): NewsletterUpdateInput => ({ ...toNewsletterInput(v), id })
