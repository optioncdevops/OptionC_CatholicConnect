import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { pastorTransferService } from '../services/pastorTransferService'
import type { PastorTransferInput, PastorTransferQuery } from '../types/PastorTransfer.types'

/** Query keys of the pastor transfer module: one place, so a transfer invalidates exactly what it changed. */
export const pastorTransferKeys = {
  all: ['pastor-transfer'] as const,
  list: (query: PastorTransferQuery) => ['pastor-transfer', 'list', query] as const,
  parishes: ['pastor-transfer', 'parishes'] as const,
}

export const usePastorTransferList = (query: PastorTransferQuery) =>
  useQuery({ queryKey: pastorTransferKeys.list(query), queryFn: () => pastorTransferService.listPastors(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useTransferParishes = () =>
  useQuery({ queryKey: pastorTransferKeys.parishes, queryFn: () => pastorTransferService.listParishes(), select: (result) => result.data })

/** A transfer answers with the `ApiResult` (the number of people moved) for the page's toast and refreshes the list. */
export function useTransferPastors() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PastorTransferInput) => pastorTransferService.transfer(input),
    onSuccess: () => client.invalidateQueries({ queryKey: pastorTransferKeys.all }),
  })
}
