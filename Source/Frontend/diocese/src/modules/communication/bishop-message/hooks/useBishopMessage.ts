import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { bishopMessageService } from '../services/bishopMessageService'
import type { BishopMessageHistoryQuery, BishopMessageInput, BishopMessageRestoreInput } from '../types/BishopMessage.types'

/** Query keys of the Bishop's Message: one place, so a save or a restore refetches the message and its history. */
export const bishopMessageKeys = {
  all: ['bishop-message'] as const,
  current: () => [...bishopMessageKeys.all, 'current'] as const,
  history: (query: BishopMessageHistoryQuery) => [...bishopMessageKeys.all, 'history', query] as const,
  version: (versionNo: number | undefined) => [...bishopMessageKeys.all, 'version', versionNo] as const,
}

/** The current message as the API knows it now. It never refetches on focus: the form holds unsaved text and the version it was loaded with, and a silent refetch must not change either. */
export const useBishopMessage = () =>
  useQuery({ queryKey: bishopMessageKeys.current(), queryFn: () => bishopMessageService.get(), select: (result) => result.data, refetchOnWindowFocus: false })

/** One page of the Message History; the previous page stays while the next loads. */
export const useBishopMessageHistory = (query: BishopMessageHistoryQuery) =>
  useQuery({ queryKey: bishopMessageKeys.history(query), queryFn: () => bishopMessageService.history(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One saved version with its text; nothing is fetched until a version number is given. Saved versions never change, so they are cached. */
export const useBishopMessageVersion = (versionNo: number | undefined) =>
  useQuery({ queryKey: bishopMessageKeys.version(versionNo), queryFn: () => bishopMessageService.version(versionNo ?? 0), select: (result) => result.data, enabled: versionNo !== undefined, staleTime: Infinity })

/** A save answers with the `ApiResult` for the page's toast; the message and the history refetch. */
export function useSaveBishopMessage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BishopMessageInput) => bishopMessageService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: bishopMessageKeys.all }),
  })
}

/** A restore answers with the `ApiResult` for the page's toast; the message and the history refetch. */
export function useRestoreBishopMessageVersion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: BishopMessageRestoreInput) => bishopMessageService.restore(input),
    onSuccess: () => client.invalidateQueries({ queryKey: bishopMessageKeys.all }),
  })
}
