import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { congregationService } from '../services/congregationService'
import type { CongregationApprovalDecision, CongregationApprovalQuery } from '../types/Congregation.types'
import type { CongregationKindConfig } from '../utils/congregationUtils'
import { congregationKeys } from './useCongregations'

/** Query keys of the Approvals inbox and the read-only switch (RC8), under the kind's root key so a decision refreshes the list's Pending column and the tabs. */
export const congregationApprovalKeys = {
  approvalList: (kind: CongregationKindConfig, query: CongregationApprovalQuery) => ['congregations', kind.key, 'approvals', query.presenceId ?? 0, 'list', query] as const,
  pendingCounts: (kind: CongregationKindConfig) => ['congregations', kind.key, 'approvals', 'pendingCounts'] as const,
  portalManaged: (kind: CongregationKindConfig, presenceId: number) => ['congregations', kind.key, 'portalManaged', presenceId] as const,
}

/** One page of the Approvals inbox (every congregation of the type, or one with `presenceId`). */
export const useCongregationApprovals = (kind: CongregationKindConfig, query: CongregationApprovalQuery) =>
  useQuery({ queryKey: congregationApprovalKeys.approvalList(kind, query), queryFn: () => congregationService.approvals(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The pending items per congregation of the type, as a map from the presence to its count. */
export const usePendingApprovalCounts = (kind: CongregationKindConfig) =>
  useQuery({
    queryKey: congregationApprovalKeys.pendingCounts(kind),
    queryFn: () => congregationService.pendingCounts(kind),
    select: (result) => new Map((result.data ?? []).map((row) => [row.presenceId, row.pendingCount])),
  })

/**
 * Whether the congregation manages the records of a presence in its portal (RC20); `undefined` until the answer arrives, so a caller offers the writes only on `false` (the
 * server refuses them anyway). It waits for a presence (`presenceId` 0 while the Member Details page reads the member).
 */
export const usePortalManaged = (kind: CongregationKindConfig, presenceId: number) =>
  useQuery({
    queryKey: congregationApprovalKeys.portalManaged(kind, presenceId),
    queryFn: () => congregationService.portalManaged(kind, presenceId),
    select: (result) => result.data?.isPortalManaged ?? false,
    enabled: presenceId > 0,
  })

/** Approves (`approve` true) or declines a pending item; a decision invalidates the kind's root key (the inbox, the Pending column, the Assignments and Parishes tabs). */
export function useDecideApproval(kind: CongregationKindConfig, approve: boolean) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationApprovalDecision) => (approve ? congregationService.approve(kind, input) : congregationService.decline(kind, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

/**
 * Whether a record form may save: Read/Write on the menu and, for the records the congregation manages in its portal (`managed`), only once the answer is `false` (RC20: no write
 * is offered until it arrives; the server refuses the writes anyway).
 */
export function useRecordWriteAccess(kind: CongregationKindConfig, presenceId: number, managed: boolean): boolean {
  const access = useFeatureAccess(kind.path)
  const portalManaged = usePortalManaged(kind, managed ? presenceId : 0)
  return access.canWrite && (!managed || portalManaged.data === false)
}
