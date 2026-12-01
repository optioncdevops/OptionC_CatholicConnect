import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { photoGalleryService } from '../services/photoGalleryService'
import type { EventPhotoQuery, PhotoEventPickQuery } from '../types/PhotoGallery.types'

/** Query keys of the photo gallery module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const photoGalleryKeys = {
  lists: ['photo-gallery', 'list'] as const,
  list: (query: EventPhotoQuery) => ['photo-gallery', 'list', query] as const,
  photo: (eventId: number, id: number) => ['photo-gallery', 'photo', eventId, id] as const,
  events: (query: PhotoEventPickQuery) => ['photo-gallery', 'events', query] as const,
}

/** One page of the photos of the event; the previous photos stay on screen while the next page loads. No event (id 0), no call. */
export const usePhotoList = (query: EventPhotoQuery) =>
  useQuery({ queryKey: photoGalleryKeys.list(query), queryFn: () => photoGalleryService.list(query), select: (result) => result.data, enabled: query.eventId > 0, placeholderData: keepPreviousData })

/** The image file of one photo; the tile and the viewer turn it into an object URL. A photo never changes, so it is kept while the page lives. */
export const usePhoto = (eventId: number, id: number) =>
  useQuery({ queryKey: photoGalleryKeys.photo(eventId, id), queryFn: () => photoGalleryService.photo(eventId, id), staleTime: Infinity, retry: false })

/** The first page of the events that match the typed text, for the event picker; the previous page stays while the next one loads. */
export const usePhotoEventPicks = (query: PhotoEventPickQuery) =>
  useQuery({ queryKey: photoGalleryKeys.events(query), queryFn: () => photoGalleryService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** An upload answers with the `ApiResult` (and the new ids) for the page's toast; the photo lists refetch. */
export function useUploadPhotos() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, files }: { eventId: number; files: File[] }): Promise<ApiResult<number[]>> => photoGalleryService.upload(eventId, files),
    onSuccess: () => client.invalidateQueries({ queryKey: photoGalleryKeys.lists }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the photo lists refetch and the photo file is dropped from the cache. */
export function useDeletePhoto() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, id }: { eventId: number; id: number }): Promise<ApiResult<null>> => photoGalleryService.remove(eventId, id),
    onSuccess: (_, { eventId, id }) => {
      client.removeQueries({ queryKey: photoGalleryKeys.photo(eventId, id) })
      return client.invalidateQueries({ queryKey: photoGalleryKeys.lists })
    },
  })
}
