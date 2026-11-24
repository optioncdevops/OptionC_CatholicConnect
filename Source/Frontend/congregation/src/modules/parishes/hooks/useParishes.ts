import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { parishService } from '../services/parishService'
import type { ParishProposalInput, ParishQuery } from '../types/Parish.types'

/** Query keys of the Parishes page; a proposal invalidates `all`. */
export const parishKeys = {
  all: ['portal-parishes'] as const,
  list: (query: ParishQuery) => ['portal-parishes', 'list', query] as const,
  options: (presenceId: number, search: string) => ['portal-parishes', 'options', presenceId, search] as const,
  presences: ['portal-parishes', 'presences'] as const,
}

/** One page of the parish links. */
export const useParishes = (query: ParishQuery) =>
  useQuery({ queryKey: parishKeys.list(query), queryFn: () => parishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The parish search of the Propose Parish dialog, on the server as the user types; nothing is read without a diocese. */
export const useParishOptions = (presenceId: number, search: string) =>
  useQuery({
    queryKey: parishKeys.options(presenceId, search),
    queryFn: () => parishService.parishOptions(presenceId, search || undefined),
    select: (result) => result.data.parishes,
    placeholderData: keepPreviousData,
    enabled: presenceId > 0,
  })

/** The dioceses of the scope. */
export const useParishPresences = () =>
  useQuery({ queryKey: parishKeys.presences, queryFn: () => parishService.presenceOptions(), select: (result) => result.data.items })

/** Proposes a parish link; the answer carries the message of the API. */
export function useProposeParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishProposalInput) => parishService.propose(input),
    onSuccess: () => client.invalidateQueries({ queryKey: parishKeys.all }),
  })
}
