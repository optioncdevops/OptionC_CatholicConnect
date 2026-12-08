import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { jobService } from '../services/jobService'
import type { AudienceGroupQuery, AudiencePlaceQuery, FormTemplateDetail, FormTemplateInput, JobApplicationFormInput, JobAudienceInput, JobInput, JobPublishInput, JobQuery, JobReopenInput, JobUpdateInput } from '../types/Job.types'

/** Query keys of the jobs module; the list key holds the whole query. */
export const jobKeys = {
  all: ['jobs'] as const,
  list: (query: JobQuery) => ['jobs', 'list', query] as const,
  detail: (id: number) => ['jobs', 'detail', id] as const,
  options: ['jobs', 'options'] as const,
  cover: (id: number) => ['jobs', 'cover', id] as const,
  employerLogo: ['jobs', 'employer-logo'] as const,
  applicationForm: (id: number) => ['jobs', 'application-form', id] as const,
  formTemplates: (query: PageQuery) => ['jobs', 'form-templates', query] as const,
  audience: (id: number) => ['jobs', 'audience', id] as const,
  audiencePlaces: (query: AudiencePlaceQuery) => ['jobs', 'audience-places', query] as const,
  audienceGroups: (query: AudienceGroupQuery) => ['jobs', 'audience-groups', query] as const,
  applicantCounts: (id: number) => ['jobs', 'applicant-counts', id] as const,
}

const useRefresh = () => {
  const client = useQueryClient()
  return () => client.invalidateQueries({ queryKey: jobKeys.all })
}

/** One page of My Jobs; the previous rows stay on screen while the next page loads. */
export const useJobList = (query: JobQuery) =>
  useQuery({ queryKey: jobKeys.list(query), queryFn: () => jobService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One job, read every time the form or the details page opens. */
export const useJob = (id: number | undefined) =>
  useQuery({ queryKey: jobKeys.detail(id ?? 0), queryFn: () => jobService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The units the poster may hire for and the lookups of the form. */
export const useJobOptions = () =>
  useQuery({ queryKey: jobKeys.options, queryFn: jobService.options, select: (result) => result.data })

/** The cover photo of a job as a `Blob` (only when it has one). */
export const useJobCover = (id: number, enabled: boolean) =>
  useQuery({ queryKey: jobKeys.cover(id), queryFn: () => jobService.cover(id), enabled })

/** The logo of the poster's unit as a `Blob` (only when it has one), read again every time: Employer Profile can change it, and its own cache is another key. */
export const useJobEmployerLogo = (enabled: boolean) =>
  useQuery({ queryKey: jobKeys.employerLogo, queryFn: jobService.employerLogo, enabled, gcTime: 0, staleTime: 0 })

/** Opens the job-description file: the file comes back as a `Blob` for the page to save. */
export const useJobFileDownload = () =>
  useMutation({ mutationFn: (id: number): Promise<Blob> => jobService.file(id) })

export function useCreateJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobInput): Promise<ApiResult<number | null>> => jobService.create(input), onSuccess: refresh })
}

export function useUpdateJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobUpdateInput): Promise<ApiResult<number | null>> => jobService.update(input), onSuccess: refresh })
}

export function usePublishJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobPublishInput): Promise<ApiResult<number | null>> => jobService.publish(input), onSuccess: refresh })
}

export function useCloseJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => jobService.close(id), onSuccess: refresh })
}

export function useReopenJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobReopenInput): Promise<ApiResult<number | null>> => jobService.reopen(input), onSuccess: refresh })
}

export function useDuplicateJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => jobService.duplicate(id), onSuccess: refresh })
}

/** The count of a job's applications per status (JP5), read every time Job Details opens; a failure only hides the number. */
export const useJobApplicantCounts = (id: number | undefined) =>
  useQuery({ queryKey: jobKeys.applicantCounts(id ?? 0), queryFn: () => jobService.applicantCounts(id ?? 0), select: (result) => result.data, enabled: id !== undefined, retry: false, refetchOnMount: 'always' })

export function useDeleteJob() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => jobService.remove(id), onSuccess: refresh })
}

export function useUploadJobCover() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ jobId, file }: { jobId: number; file: File }): Promise<ApiResult<number | null>> => jobService.uploadCover(jobId, file), onSuccess: refresh })
}

export function useRemoveJobCover() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => jobService.removeCover(id), onSuccess: refresh })
}

export function useUploadJobFile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: ({ jobId, file }: { jobId: number; file: File }): Promise<ApiResult<number | null>> => jobService.uploadFile(jobId, file), onSuccess: refresh })
}

export function useRemoveJobFile() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<number | null>> => jobService.removeFile(id), onSuccess: refresh })
}

/** The application form of a job, read every time the form or the details page opens. */
export const useJobApplicationForm = (id: number | undefined) =>
  useQuery({ queryKey: jobKeys.applicationForm(id ?? 0), queryFn: () => jobService.applicationForm(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export function useSaveJobApplicationForm() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobApplicationFormInput): Promise<ApiResult<number | null>> => jobService.saveApplicationForm(input), onSuccess: refresh })
}

/** The poster's form templates for the Load Template picker (searched on the server; read again on every open, Form Templates may have changed them). */
export const useJobFormTemplateOptions = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: jobKeys.formTemplates(query), queryFn: () => jobService.formTemplates(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData, refetchOnMount: 'always' })

/** Reads one template to load it into the builder. */
export const useLoadFormTemplate = () =>
  useMutation({ mutationFn: (id: number): Promise<ApiResult<FormTemplateDetail>> => jobService.formTemplate(id) })

export function useSaveAsFormTemplate() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: FormTemplateInput): Promise<ApiResult<number | null>> => jobService.saveFormTemplate(input), onSuccess: refresh })
}

/** Who can see a job, read every time the form or the details page opens. */
export const useJobAudience = (id: number | undefined) =>
  useQuery({ queryKey: jobKeys.audience(id ?? 0), queryFn: () => jobService.audience(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export function useSaveJobAudience() {
  const refresh = useRefresh()
  return useMutation({ mutationFn: (input: JobAudienceInput): Promise<ApiResult<number | null>> => jobService.saveAudience(input), onSuccess: refresh })
}

/** One page of the places the poster may choose (searched on the server); the previous options stay while the next search loads. */
export const useAudiencePlaces = (query: AudiencePlaceQuery, enabled: boolean) =>
  useQuery({ queryKey: jobKeys.audiencePlaces(query), queryFn: () => jobService.audiencePlaces(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** One page of the groups of one kind the poster may choose (searched on the server, JP8); the previous options stay while the next search loads. */
export const useAudienceGroups = (query: AudienceGroupQuery, enabled: boolean) =>
  useQuery({ queryKey: jobKeys.audienceGroups(query), queryFn: () => jobService.getAudienceGroups(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })
