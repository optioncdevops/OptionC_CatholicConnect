import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { dioceseService } from '../services/dioceseService'
import type { PresenceQuery } from '../types/Diocese.types'

/** Query keys of the Dioceses page. */
export const dioceseKeys = {
  list: (query: PresenceQuery) => ['portal-presences', 'list', query] as const,
  detail: (id: number) => ['portal-presences', 'detail', id] as const,
}

/** One page of the presences. */
export const usePresences = (query: PresenceQuery) =>
  useQuery({ queryKey: dioceseKeys.list(query), queryFn: () => dioceseService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One presence for the View dialog; nothing is read without an id. */
export const usePresence = (id: number | undefined) =>
  useQuery({ queryKey: dioceseKeys.detail(id ?? 0), queryFn: () => dioceseService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
