import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name (a language of a document; `LookupResult`). */
export interface CenterLookup {
  id: number
  name: string
}

/** A language of a document's current files (`CenterLanguageResult`): `fileName` is the original name of that language's file, View And Download only. */
export interface CenterLanguage extends CenterLookup {
  fileName: string | null
}

/** One category with its live published documents (`CenterCategoryResult`). */
export interface CenterCategory {
  id: number
  name: string
  description: string | null
  documentCount: number
}

/**
 * One published document (`CenterDocumentResult`). A detail the parish chose to hide (description, file type, size, updated date, uploaded by, tag, languages) comes
 * as `null` and is not shown. `fileType` is `pdf`, `word`, `excel` or `image`.
 */
export interface CenterDocument {
  id: number
  title: string
  categoryId: number
  categoryName: string
  accessMode: number
  isFeatured: boolean
  linkUrl: string | null
  description: string | null
  fileType: string | null
  fileSizeBytes: number | null
  updatedAt: string | null
  uploadedBy: string | null
  tagText: string | null
  /** The original name of the default file, saved as the download name; View And Download only. */
  fileName: string | null
  languages: CenterLanguage[] | null
}

/** The Documents Center start (`DocumentCenterSummaryResult`): the categories with counts, at most 4 featured documents and the languages of the live documents. */
export interface DocumentCenterSummary {
  categories: CenterCategory[]
  featured: CenterDocument[]
  languages: CenterLookup[]
}

/** The query of the documents list: the page, the search, the sort (`relevant`, `newest`, `title`) and the filters. */
export interface CenterDocumentQuery extends PageQuery {
  categoryId?: number
  languageId?: number
  fileType?: string
}

/** The filters of the list as the controls hold them (an id or key text, `''` for all). */
export interface CenterDocumentFilters {
  categoryId: string
  languageId: string
  fileType: string
  sortBy: string
}

/** The file of a document to read: the document and, when chosen, its language (the API picks the default language otherwise). */
export interface CenterFileRequest {
  documentId: number
  languageId?: number
}
