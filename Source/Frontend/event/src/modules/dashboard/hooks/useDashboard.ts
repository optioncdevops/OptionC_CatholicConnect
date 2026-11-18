import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { dashboardService } from '../services/dashboardService'

/** Query keys of the dashboard module. */
export const dashboardKeys = {
  all: ['dashboard'] as const,
}

/** The figures of the dashboard of the signed-in user's parish. */
export const useDashboard = () =>
  useQuery({ queryKey: dashboardKeys.all, queryFn: () => dashboardService.get(), select: (result) => result.data })

/** The Complete button of a task of the dashboard widget: answers with the `ApiResult` for the page's toast, then the dashboard refetches. */
export function useCompleteDashboardTask() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => dashboardService.completeTask(eventId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: dashboardKeys.all }),
  })
}

/** The cover image file of an event card; an image never changes, so it is kept while the page lives. Without an image id there is no call. */
export const useCardEventImage = (eventId: number, imageId: number | null) =>
  useQuery({ queryKey: ['dashboard', 'image', eventId, imageId], queryFn: () => dashboardService.eventImage(eventId, imageId ?? 0), enabled: imageId !== null, staleTime: Infinity, retry: false })

/** The logo file of a sponsor of an event card; the stored file name is part of the key, so a replaced logo is fetched again. Without a file name there is no call. */
export const useCardSponsorLogo = (eventId: number, id: number, fileName: string | null) =>
  useQuery({ queryKey: ['dashboard', 'sponsor', eventId, id, fileName], queryFn: () => dashboardService.sponsorLogo(eventId, id), enabled: fileName !== null, staleTime: Infinity, retry: false })

/** The photo file of a speaker of an event card, with the same key rule as the sponsor logo. */
export const useCardSpeakerPhoto = (eventId: number, id: number, fileName: string | null) =>
  useQuery({ queryKey: ['dashboard', 'speaker', eventId, id, fileName], queryFn: () => dashboardService.speakerPhoto(eventId, id), enabled: fileName !== null, staleTime: Infinity, retry: false })
