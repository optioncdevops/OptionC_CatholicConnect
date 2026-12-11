import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { certificateApprovalService } from '../services/certificateApprovalService'
import type { CertificateApprovalQuery, CertificateDecision, CertificateDecisionInput } from '../types/CertificateApproval.types'

/** Query keys of the Certificate Approvals module. */
export const certificateApprovalKeys = {
  all: ['certificate-approvals'] as const,
  list: (query: CertificateApprovalQuery) => ['certificate-approvals', 'list', query] as const,
  history: (itemId: number) => ['certificate-approvals', 'history', itemId] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useCertificateApprovalList = (query: CertificateApprovalQuery) =>
  useQuery({ queryKey: certificateApprovalKeys.list(query), queryFn: () => certificateApprovalService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The history of a certificate; off until a certificate is chosen. */
export const useCertificateApprovalHistory = (itemId: number | undefined) =>
  useQuery({ queryKey: certificateApprovalKeys.history(itemId ?? 0), queryFn: () => certificateApprovalService.history(itemId ?? 0), select: (result) => result.data, enabled: itemId !== undefined, gcTime: 0 })

/** Approve, reject, return or reissue (the dialog's decision); every decision refetches the grid and answers with the `ApiResult` for the page's toast. */
export const useDecideCertificate = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ decision, input }: { decision: CertificateDecision; input: CertificateDecisionInput }) =>
      decision === 'approve' ? certificateApprovalService.approve(input)
        : decision === 'reject' ? certificateApprovalService.reject(input)
          : decision === 'return' ? certificateApprovalService.return(input)
            : certificateApprovalService.reissue(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: certificateApprovalKeys.all })
    },
  })
}
