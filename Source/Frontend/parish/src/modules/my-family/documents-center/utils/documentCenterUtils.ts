import type { FieldOption } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { formatUtcDate } from '@app/utilities/dateFormat'
import { formatFileSize } from '@app/utilities/fileSize'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import type {
  CenterDocument, CenterDocumentFilters, CenterDocumentQuery, CenterFileRequest, CenterFormField, CenterFormSubmitInput, CenterFormValues, CenterLookup, MyDownloadRow,
} from '../types/DocumentCenter.types'
import { CENTER_FORM_FIELD_TYPE, CENTER_YES_NO, centerFieldName } from '../validators/DocumentCenter.validator'

/**
 * The access modes of a document (`DocumentLimits.AccessMode*`): View Only (preview), View And Download (preview and download), Link (open), Online Form (fill;
 * no file, so no preview or download).
 */
export const CENTER_ACCESS_MODE = Object.freeze({ viewOnly: 1, viewAndDownload: 2, link: 3, onlineForm: 4 } as const)

/** The statuses of a form submission (`DocumentFormLimits.Status*`). */
const SUBMISSION_STATUS = Object.freeze({ new: 1, reviewed: 2 } as const)

/** The tab key of All Documents (every category). */
export const ALL_CATEGORIES_KEY = 'all'

/** The tab key of Saved (the person's saved documents). */
export const SAVED_TAB_KEY = 'saved'

/** The tab key of My Downloads (the person's own downloads). */
export const MY_DOWNLOADS_TAB_KEY = 'downloads'

/** The tab key of My Forms (the person's own form submissions). */
export const MY_FORMS_TAB_KEY = 'forms'

/** The file type filter (`DocumentLimits.FileType*`, the API keys). */
export const FILE_TYPE_OPTIONS: FieldOption[] = [
  { value: 'pdf', label: 'PDF' },
  { value: 'word', label: 'Word' },
  { value: 'excel', label: 'Excel' },
  { value: 'image', label: 'Image' },
]

/** The sort choices (`DocumentLimits.CenterSortBy*`, the API keys); Relevant is the API default. */
export const SORT_OPTIONS: FieldOption[] = [
  { value: 'relevant', label: 'Most Relevant' },
  { value: 'newest', label: 'Newest' },
  { value: 'title', label: 'Title' },
]

/** The filters of a new list: every category, language and file type, sorted by relevance. */
export const INITIAL_CENTER_FILTERS: CenterDocumentFilters = { tab: ALL_CATEGORIES_KEY, languageId: '', fileType: '', sortBy: 'relevant' }

/** The name a file type key is shown with. */
const FILE_TYPE_LABEL: Readonly<Record<string, string>> = Object.fromEntries(FILE_TYPE_OPTIONS.map((option) => [option.value, option.label]))

/** The extension a served media type is saved with (`DocumentLimits.*ContentType`). */
const EXTENSION_OF_TYPE: Readonly<Record<string, string>> = {
  'application/pdf': '.pdf',
  'application/vnd.openxmlformats-officedocument.wordprocessingml.document': '.docx',
  'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet': '.xlsx',
  'application/msword': '.doc',
  'application/vnd.ms-excel': '.xls',
  'image/jpeg': '.jpg',
  'image/png': '.png',
}

/** The query of the list: the table state (page, search) and the filters (a category tab, or Saved only); the sort comes from the Sort select. */
export const toCenterDocumentQuery = (filters: CenterDocumentFilters, state: TableState): CenterDocumentQuery => ({
  categoryId: toPositiveInt(filters.tab),
  savedOnly: filters.tab === SAVED_TAB_KEY ? true : undefined,
  languageId: toPositiveInt(filters.languageId),
  fileType: emptyToUndefined(filters.fileType),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: emptyToUndefined(filters.sortBy),
})

/**
 * What a person may do with a document: Preview (View Only, View And Download), Download (View And Download), Open (a Link document with its link), Fill Form
 * (an Online Form).
 */
export const documentActions = (document: CenterDocument) => ({
  preview: document.accessMode === CENTER_ACCESS_MODE.viewOnly || document.accessMode === CENTER_ACCESS_MODE.viewAndDownload,
  download: document.accessMode === CENTER_ACCESS_MODE.viewAndDownload,
  open: document.accessMode === CENTER_ACCESS_MODE.link && (document.linkUrl ?? '') !== '',
  fill: document.accessMode === CENTER_ACCESS_MODE.onlineForm,
})

/** True for a link to a page of this portal (`/...`, never `//...`): it opens inside the app; any other link is an https address opened in a new tab. */
export const isPortalLink = (link: string): boolean => link.startsWith('/') && !link.startsWith('//')

/** The file to read for a document: the language chosen in the filter when the document has it, otherwise the API's default language. */
export const toFileRequest = (document: CenterDocument, languageId: string): CenterFileRequest => {
  const chosen = toPositiveInt(languageId)
  return { documentId: document.id, languageId: chosen !== undefined && document.languages?.some((language) => language.id === chosen) ? chosen : undefined }
}

/** A document title with the extension of the served media type (the download name when no original file name is known). */
const titledFileName = (title: string, file: Blob): string => `${title}${EXTENSION_OF_TYPE[file.type.toLowerCase()] ?? ''}`

/**
 * The name a downloaded file is saved under: the original name of the file asked for (the chosen language's file, else the default file), or, when the API sends
 * none, the document title with the extension of the served media type.
 */
export const downloadFileName = (document: CenterDocument, request: CenterFileRequest, file: Blob): string => {
  const original = request.languageId !== undefined ? document.languages?.find((language) => language.id === request.languageId)?.fileName : document.fileName
  return original ?? titledFileName(document.title, file)
}

/** The file to read for Download Again: the document in the language of that download (the API's default language when it has none). */
export const toDownloadAgainRequest = (row: MyDownloadRow): CenterFileRequest => ({ documentId: row.id, languageId: row.languageId ?? undefined })

/** The name a file downloaded again is saved under: the document title with the extension of the served media type (My Downloads has no file name). */
export const downloadAgainFileName = (row: MyDownloadRow, file: Blob): string => titledFileName(row.title, file)

/** The query of My Downloads: the table state; Downloaded At sorts `newest`, Title `title`. */
export const toMyDownloadQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The details of a document the parish lets parishioners see, in order (a hidden detail is `null` and left out). */
export const documentDetails = (document: CenterDocument): string[] => [
  document.fileType ? FILE_TYPE_LABEL[document.fileType] ?? document.fileType : undefined,
  document.fileSizeBytes !== null ? formatFileSize(document.fileSizeBytes) : undefined,
  document.languages && document.languages.length > 0 ? document.languages.map((language) => language.name).join(', ') : undefined,
  document.updatedAt ? `Updated ${formatUtcDate(document.updatedAt)}` : undefined,
  document.uploadedBy ? `By ${document.uploadedBy}` : undefined,
].filter((part): part is string => part !== undefined)

/** The Language filter choices: the languages the live documents of the parish are in (sent with the summary), by name. */
export const languageOptions = (languages: readonly CenterLookup[]): FieldOption[] =>
  languages.map((language) => ({ value: idToText(language.id), label: language.name })).sort((a, b) => a.label.localeCompare(b.label))

/** The name of the Save toggle of a document: Save Document, or Remove From Saved for a saved one. */
export const saveToggleLabel = (document: CenterDocument): string => (document.isSaved ? 'Remove From Saved' : 'Save Document')

/** The query of My Forms: the table state; Submitted At sorts `newest`, Title `title`. */
export const toMyFormSubmissionQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The name of a submission status. */
export const submissionStatusName = (status: number): string => (status === SUBMISSION_STATUS.reviewed ? 'Reviewed' : 'New')

/** True for a submission the parish has reviewed. */
export const isReviewedSubmission = (status: number): boolean => status === SUBMISSION_STATUS.reviewed

/** The Yes / No choices of a Yes/No field (the API's values). */
export const YES_NO_ANSWER_OPTIONS: FieldOption[] = [{ value: CENTER_YES_NO.yes, label: 'Yes' }, { value: CENTER_YES_NO.no, label: 'No' }]

/** The choices of a Single Choice or Multiple Choice field: each option is its own value. */
export const fieldChoiceOptions = (field: CenterFormField): FieldOption[] => field.options.map((option) => ({ value: option, label: option }))

/** True for a Multiple Choice field (its answer is a list). */
export const isMultipleChoiceField = (field: CenterFormField): boolean => field.fieldType === CENTER_FORM_FIELD_TYPE.multipleChoice

/** An empty fill dialog: an empty list for a Multiple Choice field, an empty text for any other. */
export const emptyCenterFormValues = (fields: readonly CenterFormField[]): CenterFormValues =>
  Object.fromEntries(fields.map((field) => [centerFieldName(field.id), isMultipleChoiceField(field) ? [] : '']))

/** The JSON body of a submit: every answered field (a trimmed text, or the chosen options of a Multiple Choice field); an empty one is left out. */
export const toCenterFormSubmitInput = (documentId: number, fields: readonly CenterFormField[], values: CenterFormValues): CenterFormSubmitInput => ({
  documentId,
  answers: fields.flatMap((field) => {
    const value = values[centerFieldName(field.id)]
    if (Array.isArray(value)) return value.length > 0 ? [{ fieldId: field.id, values: value }] : []
    const text = emptyToUndefined(value)
    return text === undefined ? [] : [{ fieldId: field.id, value: text, values: [] }]
  }),
})
