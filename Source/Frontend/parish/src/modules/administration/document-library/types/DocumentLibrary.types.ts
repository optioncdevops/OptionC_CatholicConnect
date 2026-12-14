import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a category, a language, an access mode, a status; `LookupResult`). */
export interface DocumentLookup {
  id: number
  name: string
}

/** One row of the categories grid (`DocumentCategoryResult`). */
export interface DocumentCategoryRow {
  id: number
  name: string
  description: string | null
  sortOrder: number
  isActive: boolean
  documentCount: number
}

/** The query of the categories grid: the page and an optional status (true active, false inactive). */
export interface DocumentCategoryQuery extends PageQuery {
  isActive?: boolean
}

/** The values of the category dialog. */
export interface DocumentCategoryFormValues {
  name: string
  description: string
  sortOrder: string
  isActive: boolean
}

/** The JSON body of `SaveDocumentCategory` (no id) and `UpdateDocumentCategory` (with the id). */
export interface DocumentCategoryInput {
  id?: number
  name: string
  description?: string
  sortOrder: number
  isActive: boolean
}

/** The lists of the library (`DocumentLibraryOptionsResult`): the active categories, the languages, the access modes and the statuses. */
export interface DocumentLibraryOptions {
  categories: DocumentLookup[]
  languages: DocumentLookup[]
  accessModes: DocumentLookup[]
  statuses: DocumentLookup[]
}

/** The columns every document answer has (`DocumentBaseResult`). */
export interface DocumentBase {
  id: number
  title: string
  categoryId: number
  categoryName: string
  accessMode: number
  status: number
  isFeatured: boolean
  publishFrom: string | null
  expireOn: string | null
  viewCount: number
  downloadCount: number
  updatedAt: string
}

/** One row of the documents grid (`DocumentListResult`): the language names as one comma text. */
export interface LibraryDocumentRow extends DocumentBase {
  languages: string | null
  fileCount: number
}

/** One stored file of a document, one per language (`DocumentFileResult`). */
export interface LibraryDocumentFile {
  id: number
  languageId: number
  languageName: string
  originalFileName: string
  fileExtension: string
  sizeBytes: number
  createdAt: string
}

/** One document with its files (`DocumentResult`). */
export interface LibraryDocument extends DocumentBase {
  description: string | null
  linkUrl: string | null
  keywords: string | null
  tagText: string | null
  tagDate: string | null
  showDescription: boolean
  showFileType: boolean
  showFileSize: boolean
  showUpdatedDate: boolean
  showLanguage: boolean
  showUploadedBy: boolean
  showTag: boolean
  /** True when parishioners get a reminder before the tag date. */
  remindDue: boolean
  createdByName: string | null
  files: LibraryDocumentFile[]
}

/** The query of the documents grid: the page and the filters (each left out for all). */
export interface LibraryDocumentQuery extends PageQuery {
  categoryId?: number
  status?: number
  accessMode?: number
  isFeatured?: boolean
}

/** The filters of the documents grid as the selects hold them (an id text, `''` for all). */
export interface LibraryDocumentFilters {
  categoryId: string
  status: string
  accessMode: string
  featured: string
}

/**
 * The values of the document form; `file` holds a chosen file (on an edit it adds or replaces the file of `languageId`). A Link document takes either a portal page
 * (`linkType` `portal`, its route in `portalPath`) or a web address (`linkType` `web`, the address in `linkUrl`).
 */
export interface DocumentFormValues {
  categoryId: string
  title: string
  description: string
  accessMode: string
  linkType: string
  portalPath: string
  linkUrl: string
  keywords: string
  tagText: string
  tagDate: string
  isFeatured: boolean
  publishFrom: string
  expireOn: string
  showDescription: boolean
  showFileType: boolean
  showFileSize: boolean
  showUpdatedDate: boolean
  showLanguage: boolean
  showUploadedBy: boolean
  showTag: boolean
  remindDue: boolean
  languageId: string
  file: File[]
  status: string
  notifyParishioners: boolean
}

/** The multipart fields of `SaveDocument` (no id, with the status and Notify Parishioners) and `UpdateDocument` (with the id, neither). */
export interface DocumentInput {
  id?: number
  categoryId?: number
  title: string
  description?: string
  accessMode?: number
  linkUrl?: string
  keywords?: string
  tagText?: string
  tagDate?: string
  isFeatured: boolean
  publishFrom?: string
  expireOn?: string
  showDescription: boolean
  showFileType: boolean
  showFileSize: boolean
  showUpdatedDate: boolean
  showLanguage: boolean
  showUploadedBy: boolean
  showTag: boolean
  remindDue: boolean
  languageId?: number
  file?: File
  status?: number
  notifyParishioners?: boolean
}

/** The JSON body of `SetDocumentStatus`; `notifyParishioners` sends a notification when the document is published. */
export interface DocumentStatusInput {
  id: number
  status: number
  notifyParishioners?: boolean
}

/** One preview or download of a document (`DocumentActivityResult`); `activityType` 1 Preview, 2 Download; `createdAt` is UTC. */
export interface DocumentActivityRow {
  id: number
  userId: number
  userName: string
  activityType: number
  languageName: string
  createdAt: string
}

/** The query of the activity of one document: the page (search on the user name) and an optional activity type. */
export interface DocumentActivityQuery extends PageQuery {
  documentId: number
  activityType?: number
}

/** A page of the portal a Link document may open (`DocumentPortalPageResult`). */
export interface DocumentPortalPage {
  id: number
  title: string
  routePath: string
}

/** The id, title and category of a document (`DocumentTitleResult`). */
export interface DocumentTitleRow {
  id: number
  title: string
  categoryName: string
}

/** One row of the Document Activity report (`DocumentActivityReportResult`): the previews, downloads and distinct users in the period; `lastActivityAt` is UTC. */
export interface DocumentActivityReportRow extends DocumentTitleRow {
  status: number
  previewCount: number
  downloadCount: number
  userCount: number
  lastActivityAt: string | null
}

/** The query of the Document Activity report: the period (`yyyy-MM-dd`, both days included), an optional category and the page (search on the title). */
export interface DocumentActivityReportQuery extends PageQuery {
  startDate: string
  endDate: string
  categoryId?: number
}

/** One row of Expiring Soon (`ExpiringDocumentResult`): a document with an expiry day and the days left until it. */
export interface ExpiringDocumentRow extends DocumentTitleRow {
  status: number
  isFeatured: boolean
  expireOn: string
  daysLeft: number
}

/** The query of Expiring Soon: an optional category and the page (search on the title). */
export interface ExpiringDocumentQuery extends PageQuery {
  categoryId?: number
}

/** The filters of the Document Activity report as the form holds them. */
export interface DocumentReportFormValues {
  startDate: string
  endDate: string
  categoryId: string
}
