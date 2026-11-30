import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { announcementService } from '../services/announcementService'
import type { AnnouncementInput, AnnouncementQuery } from '../types/Announcement.types'

/** Query keys of the announcements: one place, so a mutation invalidates exactly what it changed. */
export const announcementKeys = {
  all: ['announcements'] as const,
  list: (query: AnnouncementQuery) => ['announcements', 'list', query] as const,
  detail: (id: number) => ['announcements', 'detail', id] as const,
  options: ['announcements', 'options'] as const,
}

export const useAnnouncementList = (query: AnnouncementQuery) =>
  useQuery({ queryKey: announcementKeys.list(query), queryFn: () => announcementService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useAnnouncement = (id: number | undefined) =>
  useQuery({ queryKey: announcementKeys.detail(id ?? 0), queryFn: () => announcementService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The Post To options, fetched when the form opens. */
export const useAnnouncementOptions = () =>
  useQuery({ queryKey: announcementKeys.options, queryFn: () => announcementService.options(), select: (result) => result.data })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveAnnouncement(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: AnnouncementInput): Promise<ApiResult<number | null>> => (id ? announcementService.update(id, input) : announcementService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: announcementKeys.all }),
  })
}

export function useDeleteAnnouncement() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => announcementService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: announcementKeys.all }),
  })
}
