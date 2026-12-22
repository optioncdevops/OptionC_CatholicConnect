import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a role, a parish). */
export interface NewsLookup {
  id: number
  name: string
}

/** A category offered to the diocese (`IsSystem`: a system category offered in every diocese). */
export interface NewsCategory extends NewsLookup {
  isSystem: boolean
}

/** One row of the grid (`NewsListResult`); `publishAt` and `expiresAt` are UTC instants, `newsTime` is `HH:mm` or null. */
export interface NewsRow {
  id: number
  title: string
  categoryName: string
  newsType: number
  newsDate: string
  newsTime: string | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  isDiocese: boolean
  isEditable: boolean
  hasBanner: boolean
  /** Diocese items only: the users the item is meant for (target parishes and roles) and how many of them opened it; null otherwise. */
  audienceCount: number | null
  viewedCount: number | null
}

/** The news item itself (the first result set of `GetNewsById`). */
export interface NewsItem {
  id: number
  parishId: number | null
  categoryId: number
  categoryName: string
  newsType: number
  title: string
  newsDate: string
  newsTime: string | null
  author: string | null
  shortDescription: string
  description: string
  videoUrl: string | null
  sourceUrl: string | null
  bannerOriginalName: string | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  isEditable: boolean
  isDiocese: boolean
  hasBanner: boolean
  /** Diocese items only: the users the item is meant for (target parishes and roles) and how many of them opened it; null otherwise. */
  audienceCount: number | null
  viewedCount: number | null
}

/** A gallery image (kind 1) or an attachment (kind 2) of a news item. */
export interface NewsFile {
  id: number
  kind: number
  originalName: string
  contentType: string
  sizeBytes: number
  sortOrder: number
}

/** One news item with its audience, tags and files (`NewsDetailResult`). */
export interface NewsDetail {
  item: NewsItem
  parishes: NewsLookup[]
  roles: NewsLookup[]
  tags: string[]
  files: NewsFile[]
}

/** The lists of the form and the filters (`NewsOptionsResult`): the categories, the roles offered as the audience and the live main parishes of the diocese. */
export interface NewsOptions {
  categories: NewsCategory[]
  roles: NewsLookup[]
  parishes: NewsLookup[]
}

/** The query of the grid (`NewsQueryDTO`): the page and the filters (the Diocese portal sends no `source`). */
export interface NewsQuery extends PageQuery {
  categoryId?: number
  status?: number
  newsType?: number
  isFeatured?: boolean
}

/** The filters of the grid as the selects keep them (an id text, `''` for every value). */
export interface NewsFilters {
  categoryId: string
  status: string
}

/** The values of the form; `publishAt` and `expiresAt` are the local `yyyy-MM-ddTHH:mm` of the date-time fields. */
export interface NewsFormValues {
  categoryId: string
  newsType: string
  title: string
  newsDate: string
  newsTime: string
  author: string
  shortDescription: string
  description: string
  videoUrl: string
  sourceUrl: string
  tags: string[]
  status: string
  /** The id of a saved item, shown read only on an edit; empty on an add. */
  newsId: string
  /** The publish moment as a date and a time of two inputs; the date is optional for a draft. */
  publishAt: string
  expiresAt: string
  isFeatured: boolean
  allParishes: boolean
  parishIds: string[]
  roleIds: string[]
}

/** The JSON body of `SaveNews` (`NewsDTO`). */
export interface NewsInput {
  categoryId: number
  newsType: number
  title: string
  newsDate: string
  newsTime: string | null
  author: string | null
  shortDescription: string
  description: string
  videoUrl: string | null
  sourceUrl: string | null
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  parishIds: number[]
  roleIds: number[]
  tags: string[]
}

/** The JSON body of `SupportData/SaveSupportData` (Data Acquisition): a new news category of the diocese, by name (the quick add of Category). */
export interface NewsSupportDataInput {
  supportDataId: number
  name: string
}

/** The JSON body of `UpdateNews` (`NewsUpdateDTO`). */
export interface NewsUpdateInput extends NewsInput {
  id: number
}
