import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { settingsService } from '../services/settingsService'

export const settingsKeys = {
  all: ['settings'] as const,
  settings: (seminaryId: number) => ['settings', seminaryId] as const,
  sponsors: ['settings', 'sponsors'] as const,
}

export function useSettings() {
  const seminaryId = useSession((state) => state.user?.dioceseId) ?? 0
  return useQuery({ queryKey: settingsKeys.settings(seminaryId), queryFn: () => settingsService.get(), select: (result) => result.data })
}

export const useSettingsSponsors = () => useQuery({ queryKey: settingsKeys.sponsors, queryFn: () => settingsService.sponsors(), select: (result) => result.data.sponsors })

/** One change of Settings (a row saved, deleted or moved, a rule saved): the settings are read again after it. */
export function useSettingsChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: settingsKeys.all }) } })
}
