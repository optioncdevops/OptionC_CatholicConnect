import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { eventFileService } from '../services/eventFileService'
import { eventKeys, invalidateEvents } from './useEvents'

/** The image file of one cover image; the tile turns it into an object URL. An image never changes, so it is kept while the page lives. */
export const useEventImage = (eventId: number, imageId: number) =>
  useQuery({ queryKey: eventKeys.image(eventId, imageId), queryFn: () => eventFileService.image(eventId, imageId), staleTime: Infinity, retry: false })

/** The organizer logo file. The stored file name is part of the key, so a replaced logo is fetched again; no logo, no call. */
export const useOrganizerLogo = (eventId: number, fileName: string | null | undefined) =>
  useQuery({
    queryKey: eventKeys.logo(eventId, fileName ?? ''),
    queryFn: () => eventFileService.logo(eventId),
    enabled: Boolean(fileName),
    staleTime: Infinity,
    retry: false,
  })

/** An upload of cover images answers with the `ApiResult` for the page's toast; the event (with its image list) refetches. */
export function useUploadEventImages() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, files }: { eventId: number; files: File[] }): Promise<ApiResult<null>> => eventFileService.uploadImages(eventId, files),
    onSuccess: () => invalidateEvents(client),
  })
}

/** A delete of a cover image answers with the `ApiResult` for the page's toast; the event refetches and the image is dropped from the cache. */
export function useDeleteEventImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, imageId }: { eventId: number; imageId: number }): Promise<ApiResult<null>> => eventFileService.removeImage(eventId, imageId),
    onSuccess: (_, { eventId, imageId }) => {
      client.removeQueries({ queryKey: eventKeys.image(eventId, imageId) })
      void invalidateEvents(client)
    },
  })
}

/** An upload of the organizer logo answers with the `ApiResult` for the page's toast; the event refetches (its logo file name changes). */
export function useUploadOrganizerLogo() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, file }: { eventId: number; file: File }): Promise<ApiResult<null>> => eventFileService.uploadLogo(eventId, file),
    onSuccess: () => invalidateEvents(client),
  })
}

