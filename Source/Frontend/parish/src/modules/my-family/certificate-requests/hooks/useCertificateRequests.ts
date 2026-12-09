import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { certificateRequestService } from '../services/certificateRequestService'
import type { CertificateItemInput, CertificateResubmitInput, CertificateRequestInput, CertificateRequestQuery } from '../types/CertificateRequest.types'

/** Query keys of the Certificate Requests module: one place, so a write refetches the grid, the entries and the histories. */
export const certificateRequestKeys = {
  all: ['certificate-requests'] as const,
  list: (query: CertificateRequestQuery) => ['certificate-requests', 'list', query] as const,
  entries: ['certificate-requests', 'entries'] as const,
  history: (itemId: number) => ['certificate-requests', 'history', itemId] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useCertificateRequestList = (query: CertificateRequestQuery) =>
  useQuery({ queryKey: certificateRequestKeys.list(query), queryFn: () => certificateRequestService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The entries of the New Request form; read when the form opens (never from a cache: another request may have taken an entry). */
export const useCertificateEntries = (enabled: boolean) =>
  useQuery({ queryKey: certificateRequestKeys.entries, queryFn: () => certificateRequestService.entries(), select: (result) => result.data, enabled, gcTime: 0 })

/** The history of a certificate; off until a certificate is chosen. */
export const useCertificateHistory = (itemId: number | undefined) =>
  useQuery({ queryKey: certificateRequestKeys.history(itemId ?? 0), queryFn: () => certificateRequestService.history(itemId ?? 0), select: (result) => result.data, enabled: itemId !== undefined, gcTime: 0 })

/** Every write refetches the module (and the bell, which a decision of the parish fills). */
function useCertificateRequestMutation<TInput, TData>(write: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: write,
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: certificateRequestKeys.all })
    },
  })
}

/** A new request answers with the `ApiResult` (and the new id) for the page's toast. */
export const useCreateCertificateRequest = () => useCertificateRequestMutation((input: CertificateRequestInput) => certificateRequestService.create(input))

/** A cancel answers with the `ApiResult` for the page's toast. */
export const useCancelCertificateRequest = () => useCertificateRequestMutation((input: CertificateItemInput) => certificateRequestService.cancel(input))

/** The correction and resubmit of a returned certificate answers with the `ApiResult` for the page's toast. */
export const useResubmitCertificateRequest = () => useCertificateRequestMutation((input: CertificateResubmitInput) => certificateRequestService.resubmit(input))

/** A view ticket (2 minutes, single use); the grid is refetched so a viewed certificate shows "Already Downloaded" when the member comes back. */
export const useIssueCertificateTicket = () => useCertificateRequestMutation((input: CertificateItemInput) => certificateRequestService.ticket(input))
