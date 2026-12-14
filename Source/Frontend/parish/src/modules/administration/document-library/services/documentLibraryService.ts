import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  DocumentActivityQuery, DocumentActivityReportQuery, DocumentActivityReportRow, DocumentActivityRow, DocumentCategoryInput, DocumentCategoryQuery, DocumentCategoryRow,
  DocumentFamilyPick, DocumentFieldMapInput, DocumentInput, DocumentLibraryOptions, DocumentPortalPage, DocumentStatusInput, ExpiringDocumentQuery, ExpiringDocumentRow,
  FormSubmission, FormSubmissionQuery, FormSubmissionReviewInput, FormSubmissionRow, LibraryDocument, LibraryDocumentQuery, LibraryDocumentRow, OnlineForm, OnlineFormInput,
  PdfFormField, PersonalisationKey,
} from '../types/DocumentLibrary.types'

const route = (action: string) => apiPath('parish', 'DocumentLibrary', action)

const formRoute = (action: string) => apiPath('parish', 'DocumentForm', action)

/** The multipart fields of a document save; an empty optional field is left out, the flags are sent as `true` / `false`. */
const fields = (input: DocumentInput) => ({
  id: input.id,
  categoryId: input.categoryId,
  title: input.title,
  description: input.description,
  accessMode: input.accessMode,
  linkUrl: input.linkUrl,
  keywords: input.keywords,
  tagText: input.tagText,
  tagDate: input.tagDate,
  isFeatured: input.isFeatured,
  publishFrom: input.publishFrom,
  expireOn: input.expireOn,
  showDescription: input.showDescription,
  showFileType: input.showFileType,
  showFileSize: input.showFileSize,
  showUpdatedDate: input.showUpdatedDate,
  showLanguage: input.showLanguage,
  showUploadedBy: input.showUploadedBy,
  showTag: input.showTag,
  remindDue: input.remindDue,
  languageId: input.languageId,
  file: input.file,
  status: input.status,
  notifyParishioners: input.notifyParishioners,
  audience: input.audience,
  familyIds: input.familyIds,
  isPersonalised: input.isPersonalised,
})

/**
 * The Document Library (Parish API, `DocumentLibraryController`, menu feature 320): the parish's document categories and documents, paged on the server. Only the
 * Parish Admin and the Pastor change it (the API answers 403 with its message for any other role). A document save is multipart (the fields and an optional file of
 * one language); a stored file is read back through the API with the token.
 */
export const documentLibraryService = {
  categories: async (query: DocumentCategoryQuery): Promise<ApiResult<PagedResult<DocumentCategoryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DocumentCategoryRow>>>(route('GetDocumentCategories'), { params: query })),

  category: async (id: number): Promise<ApiResult<DocumentCategoryRow>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentCategoryRow>>(route('GetDocumentCategory'), { params: { id } })),

  /** The active categories, the languages, the access modes and the statuses. */
  options: async (): Promise<ApiResult<DocumentLibraryOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentLibraryOptions>>(route('GetDocumentCategoryOptions'))),

  documents: async (query: LibraryDocumentQuery): Promise<ApiResult<PagedResult<LibraryDocumentRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<LibraryDocumentRow>>>(route('GetLibraryDocuments'), { params: query })),

  document: async (id: number): Promise<ApiResult<LibraryDocument>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LibraryDocument>>(route('GetLibraryDocument'), { params: { id } })),

  /** One stored file of a document as a file (shown inline). */
  file: async (documentId: number, fileId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetLibraryDocumentFile'), { params: { documentId, fileId }, responseType: 'blob' }),

  /** The previews and downloads of one document (404 when it is not in the parish). */
  activity: async (query: DocumentActivityQuery): Promise<ApiResult<PagedResult<DocumentActivityRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DocumentActivityRow>>>(route('GetDocumentActivity'), { params: query })),

  /** The portal pages a Link document may open. */
  portalPages: async (): Promise<ApiResult<DocumentPortalPage[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentPortalPage[]>>(route('GetDocumentPortalPages'))),

  /** The previews, downloads and users of each document in a period. */
  activityReport: async (query: DocumentActivityReportQuery): Promise<ApiResult<PagedResult<DocumentActivityReportRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DocumentActivityReportRow>>>(route('GetDocumentActivityReport'), { params: query })),

  /** The documents with an expiry day still ahead, soonest first. */
  expiringDocuments: async (query: ExpiringDocumentQuery): Promise<ApiResult<PagedResult<ExpiringDocumentRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ExpiringDocumentRow>>>(route('GetExpiringDocuments'), { params: query })),

  createCategory: async (input: DocumentCategoryInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveDocumentCategory'), input)),

  updateCategory: async (input: DocumentCategoryInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDocumentCategory'), input)),

  removeCategory: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDocumentCategory'), { params: { id } })),

  /** Adds a document with its first file (none for a Link document); the answer's data is the new id. */
  create: async (input: DocumentInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveDocument'), toFormData(fields(input)))),

  /** Updates a document; a file with its language adds that language's file or replaces it. */
  update: async (input: DocumentInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateDocument'), toFormData(fields(input)))),

  /** Removes one language's file (the API refuses the last file with 422). */
  removeFile: async (documentId: number, fileId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveDocumentFile'), { params: { documentId, fileId } })),

  /** Publishes (2, optionally notifying the parishioners) or returns to draft (1). */
  setStatus: async (input: DocumentStatusInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetDocumentStatus'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteDocument'), { params: { id } })),

  /** The families of the parish for the audience picker, by family name (search on the code or the name). */
  families: async (query: PageQuery): Promise<ApiResult<PagedResult<DocumentFamilyPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DocumentFamilyPick>>>(route('GetDocumentFamilies'), { params: query })),

  /** The AcroForm fields of one current PDF file of a document (422 when the file is not a readable PDF). */
  pdfFields: async (documentId: number, fileId: number): Promise<ApiResult<PdfFormField[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PdfFormField[]>>(route('GetDocumentFormFields'), { params: { documentId, fileId } })),

  /** The data keys a PDF field may be filled with. */
  personalisationKeys: async (): Promise<ApiResult<PersonalisationKey[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PersonalisationKey[]>>(route('GetPersonalisationKeys'))),

  /** Saves the whole field map of one PDF file. */
  saveFieldMap: async (input: DocumentFieldMapInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveDocumentFieldMap'), input)),
}

/**
 * The online forms of the Document Library (Parish API, `DocumentFormController`, menu feature 320): the fields of an Online Form document and its submissions.
 * Only the Parish Admin and the Pastor read or change them (the API answers 403 with its message for any other role). The export is an `.xlsx` file read through
 * the API with the token; a refused export carries the API's message.
 */
export const documentFormService = {
  /** An Online Form document with every field (404 for any other document). */
  form: async (documentId: number): Promise<ApiResult<OnlineForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OnlineForm>>(formRoute('GetDocumentForm'), { params: { documentId } })),

  /** Saves the whole form: a field with an id is updated, one without is added, a left-out one is deleted (or deactivated when it has answers). */
  saveForm: async (input: OnlineFormInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(formRoute('SaveDocumentForm'), input)),

  submissions: async (query: FormSubmissionQuery): Promise<ApiResult<PagedResult<FormSubmissionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FormSubmissionRow>>>(formRoute('GetFormSubmissions'), { params: query })),

  submission: async (id: number): Promise<ApiResult<FormSubmission>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FormSubmission>>(formRoute('GetFormSubmission'), { params: { id } })),

  /** The submissions of the grid's filters as an `.xlsx` file (the API sends no file name). */
  exportSubmissions: async (query: FormSubmissionQuery): Promise<Blob> =>
    await httpClient.get<Blob>(formRoute('ExportFormSubmissions'), { params: query, responseType: 'blob' }),

  review: async (input: FormSubmissionReviewInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(formRoute('ReviewFormSubmission'), input)),
}
