import { useQuery } from '@tanstack/react-query'
import { rosaryService } from '../services/rosaryService'

/** Query keys of the Rosary module. */
export const rosaryKeys = {
  all: ['rosary'] as const,
  gatherings: ['rosary', 'gatherings'] as const,
}

/** The mysteries and prayers; they change rarely, so they are kept for the session. */
export const useRosary = () =>
  useQuery({ queryKey: rosaryKeys.all, queryFn: () => rosaryService.get(), select: (result) => result.data, staleTime: Infinity })

/** The rosary gatherings of the parish. */
export const useRosaryGatherings = () =>
  useQuery({ queryKey: rosaryKeys.gatherings, queryFn: () => rosaryService.getGatherings(), select: (result) => result.data })
