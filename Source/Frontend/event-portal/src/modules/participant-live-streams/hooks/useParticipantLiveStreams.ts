import { useQuery } from '@tanstack/react-query'
import { participantLiveStreamService } from '../services/participantLiveStreamService'

/** Query keys of the participant live streams module: one place. */
export const participantLiveStreamKeys = {
  list: (bookingId: number) => ['participantLiveStreams', 'list', bookingId] as const,
}

/** The live streams of a booking, read from the API every time the page opens (never from a cache). No booking (id 0), no call. */
export const useMyLiveStreams = (bookingId: number) =>
  useQuery({
    queryKey: participantLiveStreamKeys.list(bookingId),
    queryFn: () => participantLiveStreamService.list(bookingId),
    select: (result) => result.data,
    enabled: bookingId > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
    retry: false,
  })
