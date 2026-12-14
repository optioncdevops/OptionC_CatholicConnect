import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CenterDocumentPage, CenterDocumentQuery, CenterDocumentSaveInput, CenterFileRequest, DocumentCenterSummary, MyDownloadRow,
} from '../types/DocumentCenter.types'

const route = (action: string) => apiPath('parish', 'DocumentCenter', action)

/**
 * The Documents Center (Parish API, `DocumentCenterController`, menu feature 321 under My Family, Read Only for every role): the published, live documents of the
 * parish, paged and searched on the server, the person's saved documents and own downloads. A file is read through the API with the token, never through a bare URL: Preview shows it inline, Download only for a View
 * And Download document (the API answers 403 for View Only and 422 for a Link document, with its message).
 */
export const documentCenterService = {
  summary: async (): Promise<ApiResult<DocumentCenterSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentCenterSummary>>(route('GetDocumentCenterSummary'))),

  /** A page of the documents (Saved only with `savedOnly`); an empty page answers 200 with the text of the empty list as its message. */
  documents: async (query: CenterDocumentQuery): Promise<ApiResult<CenterDocumentPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CenterDocumentPage>>(route('GetCenterDocuments'), { params: query })),

  /** The person's own downloads, newest first. */
  myDownloads: async (query: PageQuery): Promise<ApiResult<PagedResult<MyDownloadRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyDownloadRow>>>(route('GetMyDownloads'), { params: query })),

  /** Adds a document to the person's saved documents (200 also when it was saved already). */
  save: async (input: CenterDocumentSaveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SaveCenterDocument'), input)),

  /** Removes a document from the person's saved documents. */
  unsave: async (documentId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('UnsaveCenterDocument'), { params: { documentId } })),

  /** The file to show in the browser (counted as a view). */
  preview: async (request: CenterFileRequest): Promise<Blob> =>
    await httpClient.get<Blob>(route('PreviewDocument'), { params: request, responseType: 'blob' }),

  /** The file to save (counted as a download). */
  download: async (request: CenterFileRequest): Promise<Blob> =>
    await httpClient.get<Blob>(route('DownloadDocument'), { params: request, responseType: 'blob' }),
}
