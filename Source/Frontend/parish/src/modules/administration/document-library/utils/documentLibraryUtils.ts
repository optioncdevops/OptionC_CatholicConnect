import type { FieldOption } from '@app/components/formControls'
import type { TableState } from '@app/components/dataTable'
import { isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  DocumentActivityQuery, DocumentActivityReportQuery, DocumentCategoryFormValues, DocumentCategoryInput, DocumentCategoryQuery, DocumentCategoryRow, DocumentFormValues,
  DocumentInput, DocumentLookup, DocumentPortalPage, DocumentReportFormValues, ExpiringDocumentQuery, LibraryDocument, LibraryDocumentFilters, LibraryDocumentQuery,
} from '../types/DocumentLibrary.types'
import {
  DOCUMENT_ACCESS_MODE, DOCUMENT_ACTIVITY_TYPE, DOCUMENT_LINK_TYPE, DOCUMENT_REPORT_LIMITS, DOCUMENT_STATUS, isPortalDocumentLink,
} from '../validators/DocumentLibrary.validator'

/** The Yes / No choices of a two-way filter (Featured, category status): `true` / `false`, `''` for all. */
export const YES_NO_OPTIONS: FieldOption[] = [{ value: 'true', label: 'Yes' }, { value: 'false', label: 'No' }]

/** The status choices of the categories grid. */
export const CATEGORY_STATUS_OPTIONS: FieldOption[] = [{ value: 'true', label: 'Active' }, { value: 'false', label: 'Inactive' }]

/** The choices of Link To on a Link document. */
export const LINK_TYPE_OPTIONS: FieldOption[] = [{ value: DOCUMENT_LINK_TYPE.portal, label: 'Portal Page' }, { value: DOCUMENT_LINK_TYPE.web, label: 'Web Address' }]

/** The activity type filter of View Activity (`DocumentLimits.Activity*`). */
export const ACTIVITY_TYPE_OPTIONS: FieldOption[] = [
  { value: idToText(DOCUMENT_ACTIVITY_TYPE.preview), label: 'Preview' },
  { value: idToText(DOCUMENT_ACTIVITY_TYPE.download), label: 'Download' },
]

/** The name of an activity type. */
export const activityTypeName = (activityType: number): string => (activityType === DOCUMENT_ACTIVITY_TYPE.download ? 'Download' : 'Preview')

/** The tab keys of Document Reports. */
export const DOCUMENT_REPORT_TABS = Object.freeze({ activity: 'activity', expiring: 'expiring' } as const)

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

/** The query of View Activity: the document, the activity type filter (`''` for both) and the table state. */
export const toDocumentActivityQuery = (documentId: number, activityType: string, state: TableState): DocumentActivityQuery => ({
  documentId,
  activityType: toPositiveInt(activityType),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The Portal Page choices: the page title, stored as its route. */
export const portalPageOptions = (pages: readonly DocumentPortalPage[]): FieldOption[] => pages.map((page) => ({ value: page.routePath, label: page.title }))

/** The first filters of the Document Activity report: the last 30 days up to today, every category. */
export const defaultDocumentReportValues = (): DocumentReportFormValues => {
  const today = todayIsoDate()
  return { startDate: shiftIsoDate(today, 0, -DOCUMENT_REPORT_LIMITS.defaultDays), endDate: today, categoryId: '' }
}

/** The query of the Document Activity report: the applied filters and the table state. */
export const toDocumentActivityReportQuery = (filters: DocumentReportFormValues, state: TableState): DocumentActivityReportQuery => ({
  startDate: filters.startDate,
  endDate: filters.endDate,
  categoryId: toPositiveInt(filters.categoryId),
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The query of Expiring Soon: the category filter (`''` for all) and the table state. */
export const toExpiringDocumentQuery = (categoryId: string, state: TableState): ExpiringDocumentQuery => ({
  categoryId: toPositiveInt(categoryId),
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

/** A new document form: every detail visible except Uploaded By (the API defaults), status Draft, a link to a portal page. */
export const emptyDocument = (): DocumentFormValues => ({
  categoryId: '',
  title: '',
  description: '',
  accessMode: '',
  linkType: DOCUMENT_LINK_TYPE.portal,
  portalPath: '',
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
  remindDue: false,
  languageId: '',
  file: [],
  status: idToText(DOCUMENT_STATUS.draft),
  notifyParishioners: false,
})

/** Fills the edit form from the API document; no file is chosen. A link starting with `/` preselects Portal Page, any other one Web Address. */
export const toDocumentFormValues = (document: LibraryDocument): DocumentFormValues => {
  const link = document.linkUrl ?? ''
  const isPortal = link === '' || isPortalDocumentLink(link)
  return {
    categoryId: idToText(document.categoryId),
    title: document.title,
    description: document.description ?? '',
    accessMode: idToText(document.accessMode),
    linkType: isPortal ? DOCUMENT_LINK_TYPE.portal : DOCUMENT_LINK_TYPE.web,
    portalPath: isPortal ? link : '',
    linkUrl: isPortal ? '' : link,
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
    remindDue: document.remindDue,
    languageId: '',
    file: [],
    status: idToText(document.status),
    notifyParishioners: false,
  }
}

/** True when the status chosen on an add is Published (Notify Parishioners is offered). */
export const isPublishedStatusText = (status: string): boolean => status === idToText(DOCUMENT_STATUS.published)

/**
 * The multipart fields of a save: the link only for a Link document (the portal page's route or the web address), the file and its language only for a file
 * document, the status and Notify Parishioners only on an add (the notification only for a published document).
 */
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
    linkUrl: used.link ? emptyToUndefined(v.linkType === DOCUMENT_LINK_TYPE.portal ? v.portalPath : v.linkUrl) : undefined,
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
    remindDue: v.remindDue,
    languageId: file ? toPositiveInt(v.languageId) : undefined,
    file,
    status: id === undefined ? toPositiveInt(v.status) : undefined,
    notifyParishioners: id === undefined && isPublishedStatusText(v.status) ? v.notifyParishioners : undefined,
  }
}
