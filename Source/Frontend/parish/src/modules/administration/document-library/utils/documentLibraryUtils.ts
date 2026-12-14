import type { FieldOption } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  DocumentCategoryFormValues, DocumentCategoryInput, DocumentCategoryQuery, DocumentCategoryRow, DocumentFormValues, DocumentInput, DocumentLookup, LibraryDocument, LibraryDocumentFilters, LibraryDocumentQuery,
} from '../types/DocumentLibrary.types'
import { DOCUMENT_ACCESS_MODE, DOCUMENT_STATUS } from '../validators/DocumentLibrary.validator'

/** The Yes / No choices of a two-way filter (Featured, category status): `true` / `false`, `''` for all. */
export const YES_NO_OPTIONS: FieldOption[] = [{ value: 'true', label: 'Yes' }, { value: 'false', label: 'No' }]

/** The status choices of the categories grid. */
export const CATEGORY_STATUS_OPTIONS: FieldOption[] = [{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }]

/** The filters of a new documents grid (all). */
export const INITIAL_DOCUMENT_FILTERS: LibraryDocumentFilters = { categoryId: '', status: '', accessMode: '', featured: '' }

/** The id the edit page received in `location.state` (`{ id }`), or `undefined`. */
export const documentIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** `'true'` / `'false'` as a flag, anything else as "not given". */
const toFlag = (text: string): boolean | undefined => (text === 'true' ? true : text === 'false' ? false : undefined)

/** The options of a lookup select. */
export const lookupOptions = (items: readonly DocumentLookup[]): FieldOption[] => items.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The name of a lookup id (an access mode, a status), or `-`. */
export const lookupName = (items: readonly DocumentLookup[] | undefined, id: number): string => items?.find((item) => item.id === id)?.name ?? '-'

/** The query of the categories grid: the table state and the status filter. */
export const toDocumentCategoryQuery = (isActive: string, state: TableState): DocumentCategoryQuery => ({
  isActive: toFlag(isActive),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of the documents grid: the table state and the filters. */
export const toLibraryDocumentQuery = (filters: LibraryDocumentFilters, state: TableState): LibraryDocumentQuery => ({
  categoryId: toPositiveInt(filters.categoryId),
  status: toPositiveInt(filters.status),
  accessMode: toPositiveInt(filters.accessMode),
  isFeatured: toFlag(filters.featured),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The status a row moves to with Publish / Unpublish. */
export const nextDocumentStatus = (status: number): number => (status === DOCUMENT_STATUS.published ? DOCUMENT_STATUS.draft : DOCUMENT_STATUS.published)

/** True for a published document. */
export const isPublishedDocument = (status: number): boolean => status === DOCUMENT_STATUS.published

/** A new category dialog. */
export const emptyDocumentCategory = (): DocumentCategoryFormValues => ({ name: '', description: '', sortOrder: '0', isActive: true })

/** Fills the category dialog from the API row. */
export const toDocumentCategoryFormValues = (category: DocumentCategoryRow): DocumentCategoryFormValues => ({
  name: category.name,
  description: category.description ?? '',
  sortOrder: intToText(category.sortOrder),
  isActive: category.isActive,
})

/** The JSON body of a category save. */
export const toDocumentCategoryInput = (id: number | undefined, v: DocumentCategoryFormValues): DocumentCategoryInput => ({
  id,
  name: v.name.trim(),
  description: emptyToUndefined(v.description),
  sortOrder: toPositiveInt(v.sortOrder) ?? 0,
  isActive: v.isActive,
})

/** Which fields an access mode uses: a file (with its language) or a link. */
export const fieldsOfAccessMode = (accessMode: string) => ({
  file: accessMode === DOCUMENT_ACCESS_MODE.viewOnly || accessMode === DOCUMENT_ACCESS_MODE.viewAndDownload,
  link: accessMode === DOCUMENT_ACCESS_MODE.link,
})

/** A new document form: every detail visible except Uploaded By (the API defaults), status Draft. */
export const emptyDocument = (): DocumentFormValues => ({
  categoryId: '',
  title: '',
  description: '',
  accessMode: '',
  linkUrl: '',
  keywords: '',
  tagText: '',
  tagDate: '',
  isFeatured: false,
  publishFrom: '',
  expireOn: '',
  showDescription: true,
  showFileType: true,
  showFileSize: true,
  showUpdatedDate: true,
  showLanguage: true,
  showUploadedBy: false,
  showTag: true,
  languageId: '',
  file: [],
  status: idToText(DOCUMENT_STATUS.draft),
})

/** Fills the edit form from the API document; no file is chosen. */
export const toDocumentFormValues = (document: LibraryDocument): DocumentFormValues => ({
  categoryId: idToText(document.categoryId),
  title: document.title,
  description: document.description ?? '',
  accessMode: idToText(document.accessMode),
  linkUrl: document.linkUrl ?? '',
  keywords: document.keywords ?? '',
  tagText: document.tagText ?? '',
  tagDate: isoDatePart(document.tagDate),
  isFeatured: document.isFeatured,
  publishFrom: isoDatePart(document.publishFrom),
  expireOn: isoDatePart(document.expireOn),
  showDescription: document.showDescription,
  showFileType: document.showFileType,
  showFileSize: document.showFileSize,
  showUpdatedDate: document.showUpdatedDate,
  showLanguage: document.showLanguage,
  showUploadedBy: document.showUploadedBy,
  showTag: document.showTag,
  languageId: '',
  file: [],
  status: idToText(document.status),
})

/** The multipart fields of a save: the link only for a Link document, the file and its language only for a file document, the status only on an add. */
export const toDocumentInput = (id: number | undefined, v: DocumentFormValues): DocumentInput => {
  const used = fieldsOfAccessMode(v.accessMode)
  const file = used.file ? v.file[0] : undefined
  const tagText = emptyToUndefined(v.tagText)
  return {
    id,
    categoryId: toPositiveInt(v.categoryId),
    title: v.title.trim(),
    description: emptyToUndefined(v.description),
    accessMode: toPositiveInt(v.accessMode),
    linkUrl: used.link ? emptyToUndefined(v.linkUrl) : undefined,
    keywords: emptyToUndefined(v.keywords),
    tagText,
    tagDate: tagText ? emptyToUndefined(v.tagDate) : undefined,
    isFeatured: v.isFeatured,
    publishFrom: emptyToUndefined(v.publishFrom),
    expireOn: emptyToUndefined(v.expireOn),
    showDescription: v.showDescription,
    showFileType: v.showFileType,
    showFileSize: v.showFileSize,
    showUpdatedDate: v.showUpdatedDate,
    showLanguage: v.showLanguage,
    showUploadedBy: v.showUploadedBy,
    showTag: v.showTag,
    languageId: file ? toPositiveInt(v.languageId) : undefined,
    file,
    status: id === undefined ? toPositiveInt(v.status) : undefined,
  }
}
