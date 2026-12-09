import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { jobAlertService } from '../services/jobAlertService'
import type { JobAlertCreated, JobAlertInput, JobAlertJobsQuery, JobAlertPauseInput, JobAlertUpdateInput } from '../types/JobAlert.types'

/**
 * Query keys of the job alerts. They sit under the job-search prefix (`seeker-job-search`), so a Save / Unsave of a job card (which reads every job list of
 * the module again) also refreshes the jobs of an alert.
 */
export const jobAlertKeys = {
  all: ['seeker-job-search', 'alerts'] as const,
  list: ['seeker-job-search', 'alerts', 'list'] as const,
  detail: (id: number) => ['seeker-job-search', 'alerts', 'detail', id] as const,
  jobs: (query: JobAlertJobsQuery) => ['seeker-job-search', 'alerts', 'jobs', query] as const,
}

/** The seeker's alerts (at most 10: a bounded list). */
export const useJobAlerts = () =>
  useQuery({ queryKey: jobAlertKeys.list, queryFn: jobAlertService.list, select: (result) => result.data, refetchOnMount: 'always' })

/** One alert to edit; no retry of a 404. */
export const useJobAlert = (id: number | undefined) =>
  useQuery({
    queryKey: jobAlertKeys.detail(id ?? 0),
    queryFn: () => jobAlertService.detail(id ?? 0),
    select: (result) => result.data,
    enabled: id !== undefined,
    refetchOnMount: 'always',
    retry: false,
  })

/** One page of the jobs an alert has found (reading it marks the alert's notices read on the server); no retry of a 404. */
export const useJobAlertJobs = (query: JobAlertJobsQuery, enabled: boolean) =>
  useQuery({
    queryKey: jobAlertKeys.jobs(query),
    queryFn: () => jobAlertService.jobs(query),
    select: (result) => result.data,
    enabled,
    placeholderData: keepPreviousData,
    refetchOnMount: 'always',
    retry: false,
  })

/** Every alert change reads the alerts and their jobs again. */
const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: jobAlertKeys.all })
}

export function useAddJobAlert() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobAlertInput): Promise<ApiResult<JobAlertCreated>> => jobAlertService.add(input), onSuccess: refresh })
}

export function useUpdateJobAlert() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobAlertUpdateInput): Promise<ApiResult<number | null>> => jobAlertService.update(input), onSuccess: refresh })
}

export function useDeleteJobAlert() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => jobAlertService.remove(id), onSuccess: refresh })
}

/** Pauses or resumes an alert. */
export function useSetJobAlertPaused() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobAlertPauseInput): Promise<ApiResult<number | null>> => jobAlertService.setPaused(input), onSuccess: refresh })
}
