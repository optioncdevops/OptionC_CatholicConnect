import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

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
  /** True when the signed-in person saved the document. */
  isSaved: boolean
  /** True when the PDF is pre-filled with the signed-in person's own details when it is opened. */
  isPersonalised: boolean
}

/**
 * The Documents Center start (`DocumentCenterSummaryResult`): the categories with counts, at most 4 featured documents, the languages of the live documents, the
 * person's saved documents and their downloads of the last 90 days.
 */
export interface DocumentCenterSummary {
  categories: CenterCategory[]
  featured: CenterDocument[]
  languages: CenterLookup[]
  savedCount: number
  downloadCount: number
}

/** A page of the documents list (`CenterDocumentPageResult`): the parish office phone comes with it. */
export interface CenterDocumentPage extends PagedResult<CenterDocument> {
  officePhone: string | null
}

/** A page of the documents list with the API's message; an empty page's message is the text of the empty list. */
export interface CenterDocumentList extends CenterDocumentPage {
  statusMessage: string
}

/** One download of the signed-in person (`MyDownloadResult`); `downloadedAt` is UTC; `canDownloadAgain` while the document is live and downloadable. */
export interface MyDownloadRow {
  activityId: number
  id: number
  title: string
  categoryName: string
  downloadedAt: string
  languageId: number | null
  languageName: string
  canDownloadAgain: boolean
}

/** A page of My Downloads with the API's message (the text shown when the page is empty). */
export interface MyDownloadList extends PagedResult<MyDownloadRow> {
  statusMessage: string
}

/** The JSON body of `SaveCenterDocument`. */
export interface CenterDocumentSaveInput {
  documentId: number
}

/** A save or an unsave of a document. */
export interface CenterDocumentSaveToggle {
  documentId: number
  save: boolean
}

/** The query of the documents list: the page, the search, the sort (`relevant`, `newest`, `title`), the filters and Saved only. */
export interface CenterDocumentQuery extends PageQuery {
  categoryId?: number
  languageId?: number
  fileType?: string
  savedOnly?: boolean
}

/** The filters of the list as the controls hold them: the tab (All Documents, a category id, Saved or My Downloads), then an id or key text, `''` for all. */
export interface CenterDocumentFilters {
  tab: string
  languageId: string
  fileType: string
  sortBy: string
}

/** The file of a document to read: the document and, when chosen, its language (the API picks the default language otherwise). */
export interface CenterFileRequest {
  documentId: number
  languageId?: number
}

/** One field of an online form as a parishioner fills it (`DocumentFormFieldBaseResult`); `fieldType` 1 Text ... 9 Yes/No (`DocumentFormLimits.Field*`). */
export interface CenterFormField {
  id: number
  label: string
  fieldType: number
  isRequired: boolean
  options: string[]
  helpText: string | null
}

/** An online form to fill (`CenterFormResult`): its active fields in order. */
export interface CenterForm {
  id: number
  title: string
  description: string | null
  fields: CenterFormField[]
}

/** The values of the fill dialog: one entry per field (`f{id}`), a list for a Multiple Choice field, a text for any other. */
export type CenterFormValues = Record<string, string | string[]>

/** One answer of `SubmitCenterForm`: `values` for a Multiple Choice field, `value` for any other (a date `yyyy-MM-dd`, Yes/No `Yes` or `No`). */
export interface CenterFormAnswer {
  fieldId: number
  value?: string
  values: string[]
}

/** The JSON body of `SubmitCenterForm`. */
export interface CenterFormSubmitInput {
  documentId: number
  answers: CenterFormAnswer[]
}

/** One of the person's own form submissions (`MyFormSubmissionResult`); `submittedAt` is UTC; `status` 1 New, 2 Reviewed. */
export interface MyFormSubmissionRow {
  id: number
  documentId: number
  title: string
  submittedAt: string
  status: number
}

/** A page of My Forms with the API's message (the text shown when the page is empty). */
export interface MyFormSubmissionList extends PagedResult<MyFormSubmissionRow> {
  statusMessage: string
}
