import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CenterDocument, CenterDocumentQuery, CenterFileRequest, DocumentCenterSummary } from '../types/DocumentCenter.types'

const route = (action: string) => apiPath('parish', 'DocumentCenter', action)

/**
 * The Documents Center (Parish API, `DocumentCenterController`, menu feature 321 under My Family, Read Only for every role): the published, live documents of the
 * parish, paged and searched on the server. A file is read through the API with the token, never through a bare URL: Preview shows it inline, Download only for a View
 * And Download document (the API answers 403 for View Only and 422 for a Link document, with its message).
 */
export const documentCenterService = {
  summary: async (): Promise<ApiResult<DocumentCenterSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DocumentCenterSummary>>(route('GetDocumentCenterSummary'))),

  documents: async (query: CenterDocumentQuery): Promise<ApiResult<PagedResult<CenterDocument>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CenterDocument>>>(route('GetCenterDocuments'), { params: query })),

  /** The file to show in the browser (counted as a view). */
  preview: async (request: CenterFileRequest): Promise<Blob> =>
    await httpClient.get<Blob>(route('PreviewDocument'), { params: request, responseType: 'blob' }),

  /** The file to save (counted as a download). */
  download: async (request: CenterFileRequest): Promise<Blob> =>
    await httpClient.get<Blob>(route('DownloadDocument'), { params: request, responseType: 'blob' }),
}
