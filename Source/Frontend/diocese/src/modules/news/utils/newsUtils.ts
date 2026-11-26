import type { TableState } from '@app/components/dataTable'
import { isoDatePart, localToUtcInstant, toInputTime, utcInstantToLocal } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { NewsDetail, NewsFile, NewsFilters, NewsFormValues, NewsInput, NewsLookup, NewsQuery, NewsUpdateInput } from '../types/News.types'
import { NEWS_STATUS, NEWS_STATUS_OPTIONS, NEWS_TYPE, NEWS_TYPE_OPTIONS } from '../validators/News.validator'

/** The id the edit and view screens received in `location.state` (`{ id }`), or `undefined`. */
export const newsIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The filters of a new list: every value. */
export const INITIAL_NEWS_FILTERS: NewsFilters = Object.freeze({ categoryId: '', status: '', newsType: '', featured: '' })

/** The filters of the list's More Filters drawer; the others stay above the table. */
export const NEWS_MORE_FILTER_KEYS = Object.freeze(['newsType', 'featured'] as const)

/** How many More Filters differ from their defaults (the count on the More Filters button). */
export const countMoreNewsFilters = (filters: NewsFilters): number => NEWS_MORE_FILTER_KEYS.filter((key) => filters[key] !== INITIAL_NEWS_FILTERS[key]).length

/** The filters with the More Filters back at their defaults; the filters above the table are kept. */
export const clearMoreNewsFilters = (filters: NewsFilters): NewsFilters =>
  NEWS_MORE_FILTER_KEYS.reduce<NewsFilters>((next, key) => ({ ...next, [key]: INITIAL_NEWS_FILTERS[key] }), filters)

/** The query of the grid: the table state and the filters. */
export const toNewsQuery = (filters: NewsFilters, state: TableState): NewsQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  status: toPositiveInt(filters.status),
  newsType: toPositiveInt(filters.newsType),
  isFeatured: filters.featured === '' ? undefined : filters.featured === 'true',
})

/** The options of a lookup select. */
export const lookupOptions = (items: NewsLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The word of a news type (`Vatican`, `Diocese`), or `-`. */
export const newsTypeName = (newsType: number): string => NEWS_TYPE_OPTIONS.find((option) => option.value === idToText(newsType))?.label ?? '-'

/** The word of a status (`Draft`, `Published`, `Archived`), or `-`. */
export const newsStatusName = (status: number): string => NEWS_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? '-'

/** The badge tone of a status. */
export const newsStatusTone = (status: number): 'success' | 'neutral' | 'warning' => {
  const value = idToText(status)
  if (value === NEWS_STATUS.published) return 'success'
  if (value === NEWS_STATUS.archived) return 'warning'
  return 'neutral'
}

/** The files of one kind, in their sort order. */
export const filesOfKind = (files: NewsFile[], kind: number): NewsFile[] => files.filter((file) => file.kind === kind).sort((a, b) => a.sortOrder - b.sortOrder || a.id - b.id)

/** A new form: a Diocese item, a draft, not featured, for all parishes and every role. */
export const emptyNews = (): NewsFormValues => ({
  categoryId: '', newsType: NEWS_TYPE.diocese, title: '', newsDate: '', newsTime: '', author: '', shortDescription: '', description: '', videoUrl: '', sourceUrl: '',
  tags: [], status: NEWS_STATUS.draft, publishAt: '', expiresAt: '', isFeatured: false, allParishes: true, parishIds: [], roleIds: [],
})

/** Fills the edit form from the API answer. */
export const toNewsFormValues = (detail: NewsDetail): NewsFormValues => ({
  categoryId: idToText(detail.item.categoryId),
  newsType: idToText(detail.item.newsType),
  title: detail.item.title,
  newsDate: isoDatePart(detail.item.newsDate),
  newsTime: toInputTime(detail.item.newsTime),
  author: detail.item.author ?? '',
  shortDescription: detail.item.shortDescription,
  description: detail.item.description,
  videoUrl: detail.item.videoUrl ?? '',
  sourceUrl: detail.item.sourceUrl ?? '',
  tags: detail.tags,
  status: idToText(detail.item.status),
  publishAt: utcInstantToLocal(detail.item.publishAt),
  expiresAt: utcInstantToLocal(detail.item.expiresAt),
  isFeatured: detail.item.isFeatured,
  allParishes: detail.item.allParishes,
  parishIds: detail.parishes.map((parish) => idToText(parish.id)),
  roleIds: detail.roles.map((role) => idToText(role.id)),
})

/** The ids of a multi-select as numbers. */
const toIds = (values: string[]): number[] => values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined)

/** The JSON body of an add; the parishes are sent only when All Parishes is off. */
export const toNewsInput = (v: NewsFormValues): NewsInput => ({
  categoryId: toPositiveInt(v.categoryId) ?? 0,
  newsType: toPositiveInt(v.newsType) ?? 0,
  title: v.title.trim(),
  newsDate: v.newsDate,
  newsTime: emptyToUndefined(toInputTime(v.newsTime)) ?? null,
  author: emptyToUndefined(v.author) ?? null,
  shortDescription: v.shortDescription.trim(),
  description: v.description,
  videoUrl: emptyToUndefined(v.videoUrl) ?? null,
  sourceUrl: emptyToUndefined(v.sourceUrl) ?? null,
  status: toPositiveInt(v.status) ?? 0,
  publishAt: localToUtcInstant(v.publishAt) ?? '',
  expiresAt: localToUtcInstant(v.expiresAt) ?? null,
  isFeatured: v.isFeatured,
  allParishes: v.allParishes,
  parishIds: v.allParishes ? [] : toIds(v.parishIds),
  roleIds: toIds(v.roleIds),
  tags: v.tags.map((tag) => tag.trim()).filter((tag) => tag !== ''),
})

/** The JSON body of an update. */
export const toNewsUpdateInput = (id: number, v: NewsFormValues): NewsUpdateInput => ({ ...toNewsInput(v), id })
