import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { CertificateApprovalHistoryRow, CertificateApprovalQuery, CertificateApprovalRow, CertificateDecisionInput } from '../types/CertificateApproval.types'

const route = (action: string) => apiPath('parish', 'CertificateApproval', action)

/**
 * Certificate Approvals (Parish API, `CertificateApprovalController`, feature 305, phase 16 step C): the certificates whose register entry is in the signed-in
 * user's parish, paged, searched and sorted on the server; approve, reject, return for correction (script 859), reissue and the history. The parish is never sent: the API takes it from the token.
 * Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const certificateApprovalService = {
  list: async (query: CertificateApprovalQuery): Promise<ApiResult<PagedResult<CertificateApprovalRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CertificateApprovalRow>>>(route('GetCertificateApprovals'), { params: query })),

  history: async (itemId: number): Promise<ApiResult<CertificateApprovalHistoryRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CertificateApprovalHistoryRow[]>>(route('GetCertificateApprovalHistory'), { params: { itemId } })),

  approve: async (input: CertificateDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ApproveCertificateRequestItem'), input)),

  reject: async (input: CertificateDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectCertificateRequestItem'), input)),

  return: async (input: CertificateDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReturnCertificateRequestItem'), input)),

  reissue: async (input: CertificateDecisionInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReissueCertificateRequestItem'), input)),
}
