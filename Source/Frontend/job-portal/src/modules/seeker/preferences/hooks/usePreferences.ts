import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { preferenceService } from '../services/preferenceService'
import type { PreferencePlaceQuery, PreferencesInput } from '../types/Preference.types'

/** Query keys of the preferences module; the place key holds the whole query. */
export const preferenceKeys = {
  all: ['seeker-preferences'] as const,
  preferences: ['seeker-preferences', 'preferences'] as const,
  places: (query: PreferencePlaceQuery) => ['seeker-preferences', 'places', query] as const,
}

/** The preferences with their options, read again every time the page opens. */
export const usePreferences = () =>
  useQuery({ queryKey: preferenceKeys.preferences, queryFn: preferenceService.get, select: (result) => result.data, refetchOnMount: 'always' })

/** One page of the places of a kind (searched on the server); the previous options stay while the next search loads. */
export const usePreferencePlaces = (query: PreferencePlaceQuery, enabled: boolean) =>
  useQuery({ queryKey: preferenceKeys.places(query), queryFn: () => preferenceService.places(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

export function useSavePreferences() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: PreferencesInput): Promise<ApiResult<number | null>> => preferenceService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: preferenceKeys.preferences }),
  })
}
