import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { todayService } from '../services/todayService'
import type { CandleInput, JournalEntryInput, JournalQuery } from '../types/Today.types'

/** Query keys of the Today module; the journal list key holds the whole query. */
export const todayKeys = {
  today: ['today', 'data'] as const,
  journal: ['today', 'journal'] as const,
  journalList: (query: JournalQuery) => ['today', 'journal', 'list', query] as const,
}

/** The data of today. */
export const useToday = () => useQuery({ queryKey: todayKeys.today, queryFn: () => todayService.getToday(), select: (result) => result.data })

/** One page of the journal; the previous rows stay on screen while the next page loads. */
export const useJournalEntries = (query: JournalQuery) =>
  useQuery({ queryKey: todayKeys.journalList(query), queryFn: () => todayService.listJournal(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useLightCandle() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: CandleInput): Promise<ApiResult<null>> => todayService.lightCandle(input), onSuccess: () => client.invalidateQueries({ queryKey: todayKeys.today }) })
}

export function useSaveJournalEntry() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: JournalEntryInput): Promise<ApiResult<null>> => todayService.saveJournalEntry(input), onSuccess: () => client.invalidateQueries({ queryKey: todayKeys.journal }) })
}

export function useDeleteJournalEntry() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => todayService.deleteJournalEntry(id), onSuccess: () => client.invalidateQueries({ queryKey: todayKeys.journal }) })
}
