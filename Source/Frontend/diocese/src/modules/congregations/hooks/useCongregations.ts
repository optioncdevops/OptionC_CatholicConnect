import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { congregationService } from '../services/congregationService'
import type { CongregationListQuery, CongregationPresenceInput, CongregationRequestInput } from '../types/Congregation.types'
import type { CongregationKindConfig } from '../utils/congregationUtils'

/** Query keys of the congregation module, per kind: one place, so a mutation invalidates exactly what it changed. */
export const congregationKeys = {
  all: (kind: CongregationKindConfig) => ['congregations', kind.key] as const,
  list: (kind: CongregationKindConfig, query: CongregationListQuery) => ['congregations', kind.key, 'list', query] as const,
  masters: (kind: CongregationKindConfig, search: string) => ['congregations', kind.key, 'masters', search] as const,
  provinces: (kind: CongregationKindConfig, congregationId: number) => ['congregations', kind.key, 'provinces', congregationId] as const,
  requests: (kind: CongregationKindConfig, query: CongregationListQuery) => ['congregations', kind.key, 'requests', query] as const,
}

export const useCongregationList = (kind: CongregationKindConfig, query: CongregationListQuery) =>
  useQuery({ queryKey: congregationKeys.list(kind, query), queryFn: () => congregationService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The masters of the Add Congregation dialog, searched on the server as the user types. */
export const useCongregationMasterOptions = (kind: CongregationKindConfig, search: string) =>
  useQuery({ queryKey: congregationKeys.masters(kind, search), queryFn: () => congregationService.masterOptions(kind, search || undefined), select: (result) => result.data ?? [], placeholderData: keepPreviousData })

/** The provinces of the chosen congregation; nothing is read until one is chosen. */
export const useCongregationProvinceOptions = (kind: CongregationKindConfig, congregationId: number | undefined) =>
  useQuery({ queryKey: congregationKeys.provinces(kind, congregationId ?? 0), queryFn: () => congregationService.provinceOptions(kind, congregationId ?? 0), select: (result) => result.data ?? [], enabled: Boolean(congregationId) })

export const useCongregationRequests = (kind: CongregationKindConfig, query: CongregationListQuery) =>
  useQuery({ queryKey: congregationKeys.requests(kind, query), queryFn: () => congregationService.requests(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useAddCongregation(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationPresenceInput) => congregationService.create(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useDeleteCongregation(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.remove(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useSendCongregationRequest(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CongregationRequestInput) => congregationService.createRequest(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}

export function useWithdrawCongregationRequest(kind: CongregationKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => congregationService.withdrawRequest(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: congregationKeys.all(kind) }),
  })
}
