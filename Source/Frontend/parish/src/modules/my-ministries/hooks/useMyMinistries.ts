import { keepPreviousData, useMutation, useQuery } from '@tanstack/react-query'
import { myMinistryService } from '../services/myMinistryService'
import type { MyMinistryQuery } from '../types/MyMinistry.types'

/** Query keys of the Groups module; the page keys hold the whole query. */
export const myMinistryKeys = {
  all: ['my-ministries'] as const,
  detail: (id: number) => ['my-ministries', 'detail', id] as const,
  activities: (query: MyMinistryQuery) => ['my-ministries', 'activities', query] as const,
  meetings: (query: MyMinistryQuery) => ['my-ministries', 'meetings', query] as const,
  meeting: (ministryId: number, id: number) => ['my-ministries', 'meeting', ministryId, id] as const,
}

/** The cards of the signed-in user's ministries. */
export const useMyMinistries = () =>
  useQuery({ queryKey: myMinistryKeys.all, queryFn: () => myMinistryService.list(), select: (result) => result.data })

/** One of the user's ministries with its member rows. */
export const useMyMinistry = (id: number) =>
  useQuery({ queryKey: myMinistryKeys.detail(id), queryFn: () => myMinistryService.get(id), select: (result) => result.data })

/** One page of the ministry's activities; the previous rows stay on screen while the next page loads. */
export const useMyMinistryActivities = (query: MyMinistryQuery) =>
  useQuery({ queryKey: myMinistryKeys.activities(query), queryFn: () => myMinistryService.activities(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the ministry's meetings; the previous rows stay on screen while the next page loads. */
export const useMyMinistryMeetings = (query: MyMinistryQuery) =>
  useQuery({ queryKey: myMinistryKeys.meetings(query), queryFn: () => myMinistryService.meetings(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One meeting of the ministry, read every time the page opens. */
export const useMyMinistryMeeting = (ministryId: number, id: number | undefined) =>
  useQuery({ queryKey: myMinistryKeys.meeting(ministryId, id ?? 0), queryFn: () => myMinistryService.meeting(ministryId, id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** Opens one attachment: the PDF file comes back as a `Blob` for the page to save. */
export function useMyMinistryAttachmentFile(ministryId: number) {
  return useMutation({ mutationFn: ({ meetingId, id }: { meetingId: number; id: number }): Promise<Blob> => myMinistryService.attachment(ministryId, meetingId, id) })
}
