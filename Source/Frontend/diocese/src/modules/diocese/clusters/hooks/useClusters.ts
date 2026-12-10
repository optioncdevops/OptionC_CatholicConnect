import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { clusterService } from '../services/clusterService'
import type { ClusterInput, ClusterQuery } from '../types/Cluster.types'

/** Query keys of the cluster module: one place, so a mutation invalidates exactly what it changed. */
export const clusterKeys = {
  all: ['clusters'] as const,
  list: (query: ClusterQuery) => ['clusters', 'list', query] as const,
  detail: (id: number) => ['clusters', 'detail', id] as const,
  options: ['clusters', 'options'] as const,
}

/** The query key prefixes of the parish and pastor transfer modules: a cluster change frees or takes parishes (parish delete) and changes the transfer targets. */
const RELATED_KEYS = [['parishes'], ['pastor-transfer']] as const

export const useClusterList = (query: ClusterQuery) =>
  useQuery({ queryKey: clusterKeys.list(query), queryFn: () => clusterService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useCluster = (id: number | undefined) =>
  useQuery({ queryKey: clusterKeys.detail(id ?? 0), queryFn: () => clusterService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useClusterOptions = () => useQuery({ queryKey: clusterKeys.options, queryFn: () => clusterService.options(), select: (result) => result.data })

export function useSaveCluster(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ClusterInput): Promise<ApiResult<number | null>> => (id ? clusterService.update(id, input) : clusterService.create(input)),
    onSuccess: async () => {
      await Promise.all([clusterKeys.all, ...RELATED_KEYS].map((queryKey) => client.invalidateQueries({ queryKey })))
    },
  })
}

export function useDeleteCluster() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => clusterService.remove(id),
    onSuccess: async () => {
      await Promise.all([clusterKeys.all, ...RELATED_KEYS].map((queryKey) => client.invalidateQueries({ queryKey })))
    },
  })
}
