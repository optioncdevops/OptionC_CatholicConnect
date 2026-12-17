import { fetchPageOrAll } from '@app/api/fetchAllPages'
import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CertificateEntry, CertificateHistoryRow, CertificateItemInput, CertificateResubmitInput, CertificateItemRow, CertificateRequestInput, CertificateRequestQuery, CertificateTicket,
} from '../types/CertificateRequest.types'

const route = (action: string) => apiPath('parish', 'CertificateRequest', action)

/**
 * Certificate Requests of the Member Portal (Parish API, `CertificateRequestController`, feature 304, phase 16 step C): the entries the member may ask a
 * certificate for, the member's requests (paged, searched and sorted on the server), a new request, cancel, the correction and resubmit of a returned certificate, the history and the single-use view ticket.
 * The member and the parish are never sent: the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const certificateRequestService = {
  entries: async (): Promise<ApiResult<CertificateEntry[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateEntry[]>>(route('GetCertificateEntries'))),

  /** One page, or every page for the table's All choice (a member's own requests stay small). */
  list: async (query: CertificateRequestQuery): Promise<ApiResult<PagedResult<CertificateItemRow>>> =>
    fetchPageOrAll(query, async (page) => unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CertificateItemRow>>>(route('GetMyCertificateRequests'), { params: page }))),

  history: async (itemId: number): Promise<ApiResult<CertificateHistoryRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateHistoryRow[]>>(route('GetMyCertificateRequestHistory'), { params: { itemId } })),

  /** The answer's data is the new request id. */
  create: async (input: CertificateRequestInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveCertificateRequest'), input)),

  ticket: async (input: CertificateItemInput): Promise<ApiResult<CertificateTicket>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<CertificateTicket>>(route('IssueCertificateTicket'), input)),

  cancel: async (input: CertificateItemInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CancelCertificateRequestItem'), input)),

  resubmit: async (input: CertificateResubmitInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ResubmitCertificateRequestItem'), input)),
}
