import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { meetingService } from '../services/meetingService'
import type { MeetingInput, MeetingKind, MeetingQuery, MeetingUpdateInput } from '../types/Meeting.types'

/** Query keys of the Meetings module: one place, so a mutation invalidates the lists and the rows. The list key holds the whole query. */
export const meetingKeys = {
  all: ['meetings'] as const,
  list: (kind: MeetingKind, query: MeetingQuery) => ['meetings', kind, 'list', query] as const,
  detail: (kind: MeetingKind, id: number) => ['meetings', kind, 'detail', id] as const,
  options: (kind: MeetingKind, ministryId: number) => ['meetings', kind, 'options', ministryId] as const,
}

/** One page of the meetings of one ministry; the previous rows stay on screen while the next page loads. */
export const useMeetings = (kind: MeetingKind, query: MeetingQuery) =>
  useQuery({ queryKey: meetingKeys.list(kind, query), queryFn: () => meetingService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The meeting of the edit form and the print page, read from the API every time the screen opens. */
export const useMeeting = (kind: MeetingKind, id: number | undefined) =>
  useQuery({ queryKey: meetingKeys.detail(kind, id ?? 0), queryFn: () => meetingService.get(kind, id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The ministry and the responsible person choices of the form and of the ministry's meetings page. */
export const useMeetingOptions = (kind: MeetingKind, ministryId: number) =>
  useQuery({ queryKey: meetingKeys.options(kind, ministryId), queryFn: () => meetingService.options(kind, ministryId), select: (result) => result.data })

/** Opens one attachment: the PDF file comes back as a `Blob` for the page to save. */
export function useMeetingAttachmentFile(kind: MeetingKind) {
  return useMutation({ mutationFn: ({ meetingId, id }: { meetingId: number; id: number }): Promise<Blob> => meetingService.attachment(kind, meetingId, id) })
}

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateMeeting(kind: MeetingKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MeetingInput): Promise<ApiResult<number>> => meetingService.create(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateMeeting(kind: MeetingKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MeetingUpdateInput): Promise<ApiResult<null>> => meetingService.update(kind, input),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteMeeting(kind: MeetingKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => meetingService.remove(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all }),
  })
}

/** An upload answers with the `ApiResult` (and the new attachment id) for the page's toast; the lists and the meeting refetch. */
export function useUploadMeetingAttachment(kind: MeetingKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ meetingId, file }: { meetingId: number; file: File }): Promise<ApiResult<number>> => meetingService.uploadAttachment(kind, meetingId, file),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all }),
  })
}

/** A removal answers with the `ApiResult` for the page's toast; the lists and the meeting refetch. */
export function useRemoveMeetingAttachment(kind: MeetingKind) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ meetingId, id }: { meetingId: number; id: number }): Promise<ApiResult<null>> => meetingService.removeAttachment(kind, meetingId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: meetingKeys.all }),
  })
}
