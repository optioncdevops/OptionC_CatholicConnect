import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { pastorTransferService } from '../services/pastorTransferService'
import type { PastorTransferInput, PastorTransferQuery } from '../types/PastorTransfer.types'

/** Query keys of the pastor transfer module: one place, so a transfer invalidates exactly what it changed. */
export const pastorTransferKeys = {
  all: ['pastor-transfer'] as const,
  list: (query: PastorTransferQuery) => ['pastor-transfer', 'list', query] as const,
  parishes: ['pastor-transfer', 'parishes'] as const,
  clusters: ['pastor-transfer', 'clusters'] as const,
}

export const usePastorTransferList = (query: PastorTransferQuery) =>
  useQuery({ queryKey: pastorTransferKeys.list(query), queryFn: () => pastorTransferService.listPastors(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useTransferParishes = () =>
  useQuery({ queryKey: pastorTransferKeys.parishes, queryFn: () => pastorTransferService.listParishes(), select: (result) => result.data })

export const useTransferClusters = () =>
  useQuery({ queryKey: pastorTransferKeys.clusters, queryFn: () => pastorTransferService.listClusters(), select: (result) => result.data })

/** The query key prefix of the cluster module: a transfer to or from a cluster changes the clergy its edit page lists. */
const CLUSTER_KEYS_ROOT = ['clusters'] as const

/** A transfer answers with the `ApiResult` (the number of people moved) for the page's toast and refreshes the list and the clusters. */
export function useTransferPastors() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PastorTransferInput) => pastorTransferService.transfer(input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: pastorTransferKeys.all }), client.invalidateQueries({ queryKey: CLUSTER_KEYS_ROOT })])
    },
  })
}
