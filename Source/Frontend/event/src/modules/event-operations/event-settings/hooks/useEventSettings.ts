import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { eventSettingService } from '../services/eventSettingService'
import type { EventPickQuery, EventSettingInput } from '../types/EventSetting.types'

/** Query keys of the event settings module: one place, so a save invalidates exactly what it changed. */
export const eventSettingKeys = {
  all: ['event-settings'] as const,
  setting: (eventId: number) => ['event-settings', 'setting', eventId] as const,
  picks: (query: EventPickQuery) => ['event-settings', 'picks', query] as const,
}

/** The settings of one event, read from the API every time the page opens (never from a cache, so the form always shows what is stored). */
export const useEventSetting = (eventId: number | undefined) =>
  useQuery({
    queryKey: eventSettingKeys.setting(eventId ?? 0),
    queryFn: () => eventSettingService.get(eventId ?? 0),
    select: (result) => result.data,
    enabled: eventId !== undefined,
    gcTime: 0,
    refetchOnWindowFocus: false,
  })

/** The first page of the events that match the typed text, for the picker; the previous page stays while the next one loads. */
export const useEventPicks = (query: EventPickQuery) =>
  useQuery({ queryKey: eventSettingKeys.picks(query), queryFn: () => eventSettingService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** A save answers with the `ApiResult` for the page's toast; the settings refetch. */
export function useUpdateEventSetting() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: EventSettingInput }): Promise<ApiResult<null>> => eventSettingService.update(eventId, input),
    onSuccess: () => client.invalidateQueries({ queryKey: eventSettingKeys.all }),
  })
}
