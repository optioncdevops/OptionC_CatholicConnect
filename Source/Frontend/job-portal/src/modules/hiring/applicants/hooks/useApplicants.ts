import { keepPreviousData, useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { applicantService } from '../services/applicantService'
import type { ApplicantJobQuery, ApplicantNoteInput, ApplicantQuery, ApplicantStatusInput, InterviewCancelInput, InterviewInput, MessageInput, NewIdAnswer } from '../types/Applicant.types'
import { HIRING_LIMITS } from '../validators/Applicant.validator'

/** Query keys of the applicants module; the list key holds the whole query. */
export const applicantKeys = {
  all: ['applicants'] as const,
  jobs: (query: ApplicantJobQuery) => ['applicants', 'jobs', query] as const,
  counts: (jobId: number) => ['applicants', 'counts', jobId] as const,
  list: (query: ApplicantQuery) => ['applicants', 'list', query] as const,
  detail: (id: number) => ['applicants', 'detail', id] as const,
  messages: (applicationId: number) => ['applicants', 'messages', applicationId] as const,
}

/** The unit's jobs for the picker. */
export const useApplicantJobs = (query: ApplicantJobQuery) =>
  useQuery({ queryKey: applicantKeys.jobs(query), queryFn: () => applicantService.jobs(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The counts of a job (only when a job is chosen); no retry of a 404. */
export const useApplicantCounts = (jobId: number | undefined) =>
  useQuery({ queryKey: applicantKeys.counts(jobId ?? 0), queryFn: () => applicantService.counts(jobId ?? 0), select: (result) => result.data, enabled: jobId !== undefined, retry: false, refetchOnMount: 'always' })

/** One page of a job's applicants (only when a job is chosen). */
export const useApplicantList = (query: ApplicantQuery | undefined) =>
  useQuery({
    queryKey: query ? applicantKeys.list(query) : [...applicantKeys.all, 'list', 'none'],
    queryFn: () => applicantService.list(query ?? { jobId: 0, pageNumber: 1, pageSize: HIRING_LIMITS.pageSizeMax, sortBy: '1' }),
    select: (result) => result.data,
    enabled: query !== undefined,
    placeholderData: keepPreviousData,
    refetchOnMount: 'always',
  })

/** One applicant, read every time the page opens; no retry of a 404. */
export const useApplicant = (id: number | undefined) =>
  useQuery({ queryKey: applicantKeys.detail(id ?? 0), queryFn: () => applicantService.detail(id ?? 0), select: (result) => result.data, enabled: id !== undefined, retry: false, gcTime: 0 })

/** Downloads a file of an application: the file comes back as a `Blob` for the page to save. */
export const useApplicantFileDownload = () =>
  useMutation({ mutationFn: ({ applicationId, fileId }: { applicationId: number; fileId: number }): Promise<Blob> => applicantService.file(applicationId, fileId) })

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: applicantKeys.all })
}

export function useChangeApplicantStatus() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ApplicantStatusInput): Promise<ApiResult<number | null>> => applicantService.changeStatus(input), onSettled: refresh })
}

export function useAddApplicantNote() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ApplicantNoteInput): Promise<ApiResult<NewIdAnswer | null>> => applicantService.addNote(input), onSuccess: refresh })
}

export function useProposeInterview() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: InterviewInput): Promise<ApiResult<NewIdAnswer | null>> => applicantService.proposeInterview(input), onSettled: refresh })
}

export function useCancelInterview() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: InterviewCancelInput): Promise<ApiResult<number | null>> => applicantService.cancelInterview(input), onSettled: refresh })
}

/** The thread of an application, newest page first; Show Older reads the next page (page size within the API's maximum of 50). */
export const useMessages = (applicationId: number) =>
  useInfiniteQuery({
    queryKey: applicantKeys.messages(applicationId),
    queryFn: ({ pageParam }) => applicantService.messages({ applicationId, pageNumber: pageParam, pageSize: HIRING_LIMITS.messagePageSize }),
    initialPageParam: 1,
    getNextPageParam: (last) => (last.data.pageNumber * last.data.pageSize < last.data.totalCount ? last.data.pageNumber + 1 : undefined),
    gcTime: 0,
  })

/** Sends a message; the thread and the applicant list (unread counts) are read again. */
export function useSendMessage() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: MessageInput): Promise<ApiResult<NewIdAnswer | null>> => applicantService.sendMessage(input), onSuccess: refresh })
}
