import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { jobSearchService } from '../services/jobSearchService'
import type { EmployerJobsQuery, EmployerKey, ExternalLinkAnswer, JobPageQuery, JobSearchQuery, MarkExternalAppliedInput } from '../types/JobSearch.types'

/** Query keys of the job-search module; a list key holds its whole query. */
export const jobSearchKeys = {
  all: ['seeker-job-search'] as const,
  filters: ['seeker-job-search', 'filters'] as const,
  find: (query: JobSearchQuery) => ['seeker-job-search', 'find', query] as const,
  detail: (id: number) => ['seeker-job-search', 'detail', id] as const,
  cover: (id: number) => ['seeker-job-search', 'cover', id] as const,
  employer: (key: EmployerKey) => ['seeker-job-search', 'employer', key.unitKind, key.unitId] as const,
  employerJobs: (query: EmployerJobsQuery) => ['seeker-job-search', 'employer-jobs', query] as const,
  employerLogo: (key: EmployerKey) => ['seeker-job-search', 'employer-logo', key.unitKind, key.unitId] as const,
  saved: (query: JobPageQuery) => ['seeker-job-search', 'saved', query] as const,
  viewed: (query: JobPageQuery) => ['seeker-job-search', 'viewed', query] as const,
  forYou: (query: JobPageQuery) => ['seeker-job-search', 'for-you', query] as const,
}

/** The options of the Find Jobs filters. */
export const useJobFilters = () =>
  useQuery({ queryKey: jobSearchKeys.filters, queryFn: jobSearchService.filters, select: (result) => result.data })

/** One page of Find Jobs, read again on every visit (an application may have changed its status); the previous rows stay while the next page loads. */
export const useFindJobs = (query: JobSearchQuery) =>
  useQuery({ queryKey: jobSearchKeys.find(query), queryFn: () => jobSearchService.find(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** The job page, read again every time it opens (each read records Recently Viewed); no retry of a 404. */
export const useJobDetail = (id: number | undefined) =>
  useQuery({ queryKey: jobSearchKeys.detail(id ?? 0), queryFn: () => jobSearchService.detail(id ?? 0), select: (result) => result.data, enabled: id !== undefined, refetchOnMount: 'always', retry: false })

/** The cover photo of a job (only when it has one). */
export const useJobCover = (id: number, enabled: boolean) =>
  useQuery({ queryKey: jobSearchKeys.cover(id), queryFn: () => jobSearchService.cover(id), enabled })

/** Downloads the job-description file: it comes back as a `Blob` for the page to save. */
export const useJobDescriptionFile = () =>
  useMutation({ mutationFn: (id: number): Promise<Blob> => jobSearchService.descriptionFile(id) })

/** The Employer page; no retry of a 404. */
export const useEmployer = (key: EmployerKey | undefined) =>
  useQuery({
    queryKey: jobSearchKeys.employer(key ?? { unitKind: 0, unitId: 0 }),
    queryFn: () => jobSearchService.employer(key ?? { unitKind: 0, unitId: 0 }),
    select: (result) => result.data,
    enabled: key !== undefined,
    retry: false,
  })

/** One page of the employer's jobs. */
export const useEmployerJobs = (query: EmployerJobsQuery, enabled: boolean) =>
  useQuery({ queryKey: jobSearchKeys.employerJobs(query), queryFn: () => jobSearchService.employerJobs(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** The logo of an employer (only when it has one). */
export const useEmployerLogo = (key: EmployerKey, enabled: boolean) =>
  useQuery({ queryKey: jobSearchKeys.employerLogo(key), queryFn: () => jobSearchService.employerLogo(key), enabled })

/** One page of Saved Jobs. */
export const useSavedJobs = (query: JobPageQuery) =>
  useQuery({ queryKey: jobSearchKeys.saved(query), queryFn: () => jobSearchService.savedJobs(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** One page of Recently Viewed. */
export const useRecentlyViewed = (query: JobPageQuery) =>
  useQuery({ queryKey: jobSearchKeys.viewed(query), queryFn: () => jobSearchService.recentlyViewed(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** One page of Jobs for You (read again on every visit: the ranking follows the seeker's profile and preferences). */
export const useJobsForYou = (query: JobPageQuery) =>
  useQuery({ queryKey: jobSearchKeys.forYou(query), queryFn: () => jobSearchService.jobsForYou(query), select: (result) => result.data, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** Every list and job page shows the saved mark, so a save or unsave reads them again. */
const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: jobSearchKeys.all })
}

/** Saves (`saved` true) or unsaves a job. */
export function useToggleSavedJob() {
  const refresh = useRefresh()
  return useMutation({
    mutationFn: ({ jobId, saved }: { jobId: number; saved: boolean }): Promise<ApiResult<number | null>> => (saved ? jobSearchService.save(jobId) : jobSearchService.unsave(jobId)),
    onSuccess: refresh,
  })
}

/** Records the click on Apply On Website and answers the link (the job page is read again when the notice closes). */
export const useOpenExternalLink = () =>
  useMutation({ mutationFn: (jobId: number): Promise<ApiResult<ExternalLinkAnswer>> => jobSearchService.openExternalLink(jobId) })

/** Sets or clears "I applied". */
export function useMarkExternalApplied() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: MarkExternalAppliedInput): Promise<ApiResult<number | null>> => jobSearchService.markExternalApplied(input), onSuccess: refresh })
}
