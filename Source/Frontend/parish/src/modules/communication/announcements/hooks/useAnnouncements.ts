import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { announcementService } from '../services/announcementService'
import type { AnnouncementInput, AnnouncementQuery, AnnouncementUpdateInput } from '../types/Announcement.types'

/** Query keys of the Announcements module; the list key holds the whole query. */
export const announcementKeys = {
  all: ['announcements'] as const,
  list: (query: AnnouncementQuery) => ['announcements', 'list', query] as const,
  detail: (id: number) => ['announcements', 'detail', id] as const,
  options: ['announcements', 'options'] as const,
}

/** One page of the visible announcements; the previous rows stay on screen while the next page loads. */
export const useAnnouncements = (query: AnnouncementQuery) =>
  useQuery({ queryKey: announcementKeys.list(query), queryFn: () => announcementService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One announcement, read every time the form or the view dialog opens. */
export const useAnnouncement = (id: number | undefined) =>
  useQuery({ queryKey: announcementKeys.detail(id ?? 0), queryFn: () => announcementService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The audiences of the form. */
export const useAnnouncementOptions = () =>
  useQuery({ queryKey: announcementKeys.options, queryFn: () => announcementService.options(), select: (result) => result.data })

export function useCreateAnnouncement() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: AnnouncementInput): Promise<ApiResult<number>> => announcementService.create(input), onSuccess: () => client.invalidateQueries({ queryKey: announcementKeys.all }) })
}

export function useUpdateAnnouncement() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: AnnouncementUpdateInput): Promise<ApiResult<null>> => announcementService.update(input), onSuccess: () => client.invalidateQueries({ queryKey: announcementKeys.all }) })
}

export function useDeleteAnnouncement() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => announcementService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: announcementKeys.all }) })
}