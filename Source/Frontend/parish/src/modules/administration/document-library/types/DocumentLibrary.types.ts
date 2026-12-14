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

/** The values of the document form; `file` holds a chosen file (on an edit it adds or replaces the file of `languageId`). */
export interface DocumentFormValues {
  categoryId: string
  title: string
  description: string
  accessMode: string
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
  languageId: string
  file: File[]
  status: string
}

/** The multipart fields of `SaveDocument` (no id, with the status) and `UpdateDocument` (with the id, no status). */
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
  languageId?: number
  file?: File
  status?: number
}

/** The JSON body of `SetDocumentStatus`. */
export interface DocumentStatusInput {
  id: number
  status: number
}
