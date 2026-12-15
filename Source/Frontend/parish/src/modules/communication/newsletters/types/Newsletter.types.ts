import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a role, a parish). */
export interface NewsletterLookup {
  id: number
  name: string
}

/** A publication offered to the diocese (`IsSystem`: a system publication offered in every diocese). */
export interface NewsletterPublication extends NewsletterLookup {
  isSystem: boolean
}

/** One row of the grid (`NewsletterListResult`); `issueDate` is `yyyy-MM-dd`, `publishAt` a UTC instant. */
export interface NewsletterRow {
  id: number
  title: string
  publicationName: string
  issuePeriod: string | null
  issueDate: string
  sourceType: number
  hasFile: boolean
  hasCover: boolean
  isCurrent: boolean
  status: number
  publishAt: string
  isFeatured: boolean
  isDiocese: boolean
  isEditable: boolean
}

/** The newsletter itself (the first result set of `GetNewsletterById`). */
export interface NewsletterItem {
  id: number
  parishId: number | null
  publicationId: number
  publicationName: string
  title: string
  issuePeriod: string | null
  issueDate: string
  shortDescription: string | null
  sourceType: number
  externalUrl: string | null
  coverOriginalName: string | null
  isCurrent: boolean
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  isEditable: boolean
  isDiocese: boolean
  hasCover: boolean
  hasFile: boolean
}

/** The issue file of a newsletter (kind 2). */
export interface NewsletterFile {
  id: number
  kind: number
  originalName: string
  contentType: string
  sizeBytes: number
}

/** One newsletter with its audience and its file (`NewsletterDetailResult`). */
export interface NewsletterDetail {
  item: NewsletterItem
  parishes: NewsletterLookup[]
  roles: NewsletterLookup[]
  files: NewsletterFile[]
}

/** The body of the quick add of a newsletter category (Parish API `SupportData/SaveSupportData`, Data Acquisition list 8). */
export interface NewsletterCategoryInput {
  supportDataId: number
  name: string
}

/** The value of the quick add dialog: the name of the new category. */
export interface NewsletterCategoryFormValues {
  name: string
}

/** The lists of the form and the filters (`NewsletterOptionsResult`); the parishes are empty in the Parish portal. */
export interface NewsletterOptions {
  publications: NewsletterPublication[]
  roles: NewsletterLookup[]
  parishes: NewsletterLookup[]
}

/** The query of the grid (`NewsletterQueryDTO`): `source` 0 all, 1 the parish's own, 2 the diocese's; `year` the year of the issue date. */
export interface NewsletterQuery extends PageQuery {
  publicationId?: number
  status?: number
  isFeatured?: boolean
  isCurrent?: boolean
  year?: number
  source?: number
}

/** The filters of the grid as the selects keep them (an id text, `''` for every value). */
export interface NewsletterFilters {
  publicationId: string
  status: string
  source: string
}

/** The body of `SetCurrentNewsletter`. */
export interface NewsletterCurrentInput {
  id: number
  isCurrent: boolean
}

/** The two uploads of a newsletter: the issue file and the cover image. */
export type NewsletterUploadKind = 'issueFile' | 'cover'

/** The values of the form; `publishAt` and `expiresAt` are the local `yyyy-MM-ddTHH:mm` of the date-time fields, `cover` and `issueFile` the files queued to send after the save. */
export interface NewsletterFormValues {
  publicationId: string
  title: string
  issuePeriod: string
  issueDate: string
  shortDescription: string
  sourceType: string
  externalUrl: string
  isCurrent: boolean
  status: string
  /** The id of a saved newsletter, shown read only on an edit; empty on an add. */
  newsletterId: string
  /** Optional for a draft. */
  publishAt: string
  expiresAt: string
  isFeatured: boolean
  roleIds: string[]
  cover: File[]
  issueFile: File[]
}

/** The JSON body of `SaveNewsletter` (`NewsletterDTO`); the Parish API ignores `allParishes` and `parishIds`. */
export interface NewsletterInput {
  publicationId: number
  title: string
  issuePeriod: string | null
  issueDate: string
  shortDescription: string | null
  sourceType: number
  externalUrl: string | null
  isCurrent: boolean
  status: number
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
  allParishes: boolean
  parishIds: number[]
  roleIds: number[]
}

/** The JSON body of `UpdateNewsletter` (`NewsletterUpdateDTO`). */
export interface NewsletterUpdateInput extends NewsletterInput {
  id: number
}
