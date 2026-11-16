import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { meetingService } from '../services/meetingService'
import type { MeetingInput } from '../types/Meeting.types'
import type { ActivityOwnerConfig } from '../utils/activityUtils'

/** Query keys of the minutes of meeting: one place, so a mutation invalidates exactly what it changed. Every key starts with the ministry kind, so the four never share a cache entry. */
export const meetingKeys = {
  all: (owner: ActivityOwnerConfig) => ['meetings', owner.key] as const,
  list: (owner: ActivityOwnerConfig, ownerId: number, query: PageQuery) => ['meetings', owner.key, 'list', ownerId, query] as const,
  detail: (owner: ActivityOwnerConfig, id: number) => ['meetings', owner.key, 'detail', id] as const,
  options: (owner: ActivityOwnerConfig, ownerId: number, search: string) => ['meetings', owner.key, 'options', ownerId, search] as const,
}

export const useMeetingList = (owner: ActivityOwnerConfig, ownerId: number, query: PageQuery) =>
  useQuery({ queryKey: meetingKeys.list(owner, ownerId, query), queryFn: () => meetingService.list(owner, ownerId, query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMeeting = (owner: ActivityOwnerConfig, id: number | undefined) =>
  useQuery({ queryKey: meetingKeys.detail(owner, id ?? 0), queryFn: () => meetingService.get(owner, id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The ministry's facts and the members matching `search` for the responsible-person select (the previous list stays while a new search loads, rule F-14). */
export const useMeetingOptions = (owner: ActivityOwnerConfig, ownerId: number, search: string) =>
  useQuery({ queryKey: meetingKeys.options(owner, ownerId, search), queryFn: () => meetingService.options(owner, ownerId, search), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveMeeting(owner: ActivityOwnerConfig, ownerId: number, id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MeetingInput): Promise<ApiResult<number | null>> => (id ? meetingService.update(owner, id, input) : meetingService.create(owner, ownerId, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all(owner) }),
  })
}

export function useDeleteMeeting(owner: ActivityOwnerConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => meetingService.remove(owner, id),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all(owner) }),
  })
}

/** Uploads a PDF to a saved meeting; the meeting refetches (its attachment list and the list's count). */
export function useUploadMeetingAttachment(owner: ActivityOwnerConfig, meetingId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<number>> => meetingService.uploadAttachment(owner, meetingId, file),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all(owner) }),
  })
}

export function useRemoveMeetingAttachment(owner: ActivityOwnerConfig, meetingId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (attachmentId: number): Promise<ApiResult<null>> => meetingService.removeAttachment(owner, meetingId, attachmentId),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all(owner) }),
  })
}

/** Downloads one attachment as a file; the page saves it with `downloadBlob`. */
export const useDownloadMeetingAttachment = (owner: ActivityOwnerConfig, meetingId: number) =>
  useMutation({ mutationFn: (attachmentId: number): Promise<Blob> => meetingService.downloadAttachment(owner, meetingId, attachmentId) })
