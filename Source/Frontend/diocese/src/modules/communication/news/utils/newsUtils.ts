import type { TableState } from '@app/components/dataTable'
import { isoDatePart, localToUtcInstant, toInputTime, utcInstantToLocal } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { NewsDetail, NewsFile, NewsFilters, NewsFormValues, NewsInput, NewsLookup, NewsQuery, NewsUpdateInput } from '../types/News.types'
import { NEWS_STATUS, NEWS_STATUS_OPTIONS, NEWS_TYPE, NEWS_TYPE_OPTIONS } from '../validators/News.validator'

/** The Data Acquisition page: its write right lets the person add a category through the + of a select. */
export const DATA_ACQUISITION_PATH = '/data-acquisition'

/** The id the edit and view screens received in `location.state` (`{ id }`), or `undefined`. */
export const newsIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The filters of a new list: every value. */
export const INITIAL_NEWS_FILTERS: NewsFilters = Object.freeze({ categoryId: '', status: '' })

/** The query of the grid: the table state and the filters. */
export const toNewsQuery = (filters: NewsFilters, state: TableState): NewsQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  categoryId: toPositiveInt(filters.categoryId),
  status: toPositiveInt(filters.status),
})

/** The options of a lookup select. */
export const lookupOptions = (items: NewsLookup[]) => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The reach of a diocese item: the viewed and audience counts and the whole percentage viewed (0 when nobody is in the audience); null when the API sent none. */
export const newsReach = (item: { audienceCount: number | null; viewedCount: number | null }): { viewed: number; audience: number; percent: number; text: string } | null => {
  if (item.audienceCount === null || item.viewedCount === null) return null
  const percent = item.audienceCount === 0 ? 0 : Math.round((item.viewedCount / item.audienceCount) * 100)
  return { viewed: item.viewedCount, audience: item.audienceCount, percent, text: `${String(item.viewedCount)} / ${String(item.audienceCount)} (${String(percent)}%)` }
}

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
  tags: [], status: NEWS_STATUS.draft, newsId: '', publishAt: '', expiresAt: '', isFeatured: false, allParishes: true, parishIds: [], roleIds: [],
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
  newsId: idToText(detail.item.id),
  publishAt: utcInstantToLocal(detail.item.publishAt),
  expiresAt: utcInstantToLocal(detail.item.expiresAt),
  isFeatured: detail.item.isFeatured,
  allParishes: detail.item.allParishes,
  parishIds: detail.parishes.map((parish) => idToText(parish.id)),
  roleIds: detail.roles.map((role) => idToText(role.id)),
})

/** The ids of a multi-select as numbers. */
const toIds = (values: string[]): number[] => values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined)

/** Now as a UTC instant without milliseconds: the API needs a publish moment, so a draft saved without a Publish At takes the moment it was saved. */
const nowInstant = (): string => new Date().toISOString().replace(/\.\d{3}Z$/, 'Z')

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
  publishAt: localToUtcInstant(v.publishAt) ?? nowInstant(),
  expiresAt: localToUtcInstant(v.expiresAt) ?? null,
  isFeatured: v.isFeatured,
  allParishes: v.allParishes,
  parishIds: v.allParishes ? [] : toIds(v.parishIds),
  roleIds: toIds(v.roleIds),
  tags: v.tags.map((tag) => tag.trim()).filter((tag) => tag !== ''),
})

/** The JSON body of an update. */
export const toNewsUpdateInput = (id: number, v: NewsFormValues): NewsUpdateInput => ({ ...toNewsInput(v), id })
