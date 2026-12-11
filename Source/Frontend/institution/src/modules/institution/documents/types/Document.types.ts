import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A document of the Documents list (`InstitutionDocument/GetDocuments`): the stored file name never reaches the browser; the file comes from `GetDocumentFile`. */
export interface InstitutionDocumentRow {
  id: number
  documentTypeId: number
  documentTypeName: string
  title: string
  documentDate: string | null
  validTo: string | null
  originalFileName: string
  contentType: string
  sizeBytes: number
  uploadedByName: string | null
  uploadedAt: string
}

/** One document with its notes (`InstitutionDocument/GetDocumentById`, the Edit Document page). */
export interface InstitutionDocumentDetail extends InstitutionDocumentRow {
  notes: string | null
}

/** A document type (`InstitutionDocument/GetDocumentTypes`). */
export interface DocumentTypeOption {
  id: number
  name: string
}

/** The query of the Documents list: paging, search, sort and the type filter. */
export interface InstitutionDocumentQuery extends PageQuery {
  documentTypeId?: number
}

/** The values of the Upload Document / Edit Document form (dates as `yyyy-MM-dd`). */
export interface InstitutionDocumentFormValues {
  documentTypeId: string
  title: string
  documentDate: string
  validTo: string
  notes: string
}

/** The described fields of a save. */
export interface InstitutionDocumentFieldsInput {
  documentTypeId: number
  title: string
  documentDate?: string
  validTo?: string
  notes?: string
}

/** The multipart body of `InstitutionDocument/SaveDocument`. */
export interface InstitutionDocumentUploadInput extends InstitutionDocumentFieldsInput {
  file: File
}

/** The body of `InstitutionDocument/UpdateDocument`. */
export interface InstitutionDocumentUpdateInput extends InstitutionDocumentFieldsInput {
  id: number
}

/** The edit identity of `/edit-document` (`location.state`). */
export interface DocumentRecordState {
  id: number
}
