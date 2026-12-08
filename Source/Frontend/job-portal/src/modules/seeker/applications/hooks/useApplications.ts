import { keepPreviousData, useInfiniteQuery, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { applicationService } from '../services/applicationService'
import type { ApplyAnswer, ApplyInput, InterviewAnswerInput, MessageInput, MyApplicationsQuery, NewIdAnswer } from '../types/Application.types'
import { HIRING_LIMITS } from '../validators/Application.validator'

/** Query keys of the applications module; the list key holds the whole query. */
export const applicationKeys = {
  all: ['seeker-applications'] as const,
  applyForm: (jobId: number) => ['seeker-applications', 'apply-form', jobId] as const,
  list: (query: MyApplicationsQuery) => ['seeker-applications', 'list', query] as const,
  detail: (id: number) => ['seeker-applications', 'detail', id] as const,
  messages: (applicationId: number) => ['seeker-applications', 'messages', applicationId] as const,
}

/** The apply form of a job, read again every time the page opens; no retry of a 404. */
export const useApplyForm = (jobId: number | undefined) =>
  useQuery({
    queryKey: applicationKeys.applyForm(jobId ?? 0),
    queryFn: () => applicationService.applyForm(jobId ?? 0),
    select: (result) => result.data,
    enabled: jobId !== undefined,
    refetchOnMount: 'always',
    retry: false,
  })

/** One page of My Applications. */
export const useMyApplications = (query: MyApplicationsQuery) =>
  useQuery({ queryKey: applicationKeys.list(query), queryFn: () => applicationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** One application, read every time the page opens (JP5: the interviews and the unread count change); no retry of a 404. */
export const useMyApplication = (id: number | undefined) =>
  useQuery({ queryKey: applicationKeys.detail(id ?? 0), queryFn: () => applicationService.detail(id ?? 0), select: (result) => result.data, enabled: id !== undefined, retry: false, refetchOnMount: 'always' })

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: applicationKeys.all })
}

export function useApply() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: ApplyInput): Promise<ApiResult<ApplyAnswer | null>> => applicationService.apply(input), onSuccess: refresh })
}

export function useWithdrawApplication() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => applicationService.withdraw(id), onSuccess: refresh })
}

/** The thread of an application, newest page first; Show Older reads the next page (page size within the API's maximum of 50). */
export const useMessages = (applicationId: number) =>
  useInfiniteQuery({
    queryKey: applicationKeys.messages(applicationId),
    queryFn: ({ pageParam }) => applicationService.messages({ applicationId, pageNumber: pageParam, pageSize: HIRING_LIMITS.messagePageSize }),
    initialPageParam: 1,
    getNextPageParam: (last) => (last.data.pageNumber * last.data.pageSize < last.data.totalCount ? last.data.pageNumber + 1 : undefined),
    gcTime: 0,
  })

/** Sends a message; the thread and the list (unread counts) are read again. */
export function useSendMessage() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: MessageInput): Promise<ApiResult<NewIdAnswer | null>> => applicationService.sendMessage(input), onSuccess: refresh })
}

export function useAcceptInterview() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => applicationService.acceptInterview(id), onSettled: refresh })
}

export function useAskAnotherTime() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: InterviewAnswerInput): Promise<ApiResult<number | null>> => applicationService.askAnotherTime(input), onSettled: refresh })
}
