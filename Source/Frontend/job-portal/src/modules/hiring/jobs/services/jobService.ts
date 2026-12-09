import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  AudienceGroup, AudienceGroupQuery, AudiencePlace, AudiencePlaceQuery, FormTemplateDetail, JobApplicantCounts, FormTemplateInput, FormTemplateRow, JobApplicationForm, JobApplicationFormInput, JobAudience, JobAudienceInput, JobDetail, JobInput,
  JobOptions, JobPublishInput, JobQuery, JobReopenInput, JobRow, JobUpdateInput,
} from '../types/Job.types'

const route = (action: string) => apiPath('jobPortal', 'Job', action)
const templateRoute = (action: string) => apiPath('jobPortal', 'FormTemplate', action)

/**
 * The poster's jobs (Job Portal API, `JobController`, poster accounts only; the unit is the token account's): My Jobs paged, searched and sorted on the server,
 * one job, the form options, the save (JSON) and the state actions. The cover photo and the job-description file are sent as multipart after the first save
 * (they need the job id) and read back through the API as files (never a bare URL). The employer logo of the poster's unit comes from `EmployerController`.
 * The application form (JP1b) is read and saved after the job (`GetJobForm`, `SaveJobForm`); Load Template and Save As Template use `FormTemplateController`.
 * Who can see the job (JP2) is read and saved after the job too (`GetJobAudience`, `SaveJobAudience`); the place picker reads `GetAudiencePlaces`, the group
 * picker (JP8) `GetAudienceGroups`.
 */
export const jobService = {
  list: async (query: JobQuery): Promise<ApiResult<PagedResult<JobRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<JobRow>>>(route('GetMyJobs'), { params: query })),

  get: async (id: number): Promise<ApiResult<JobDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobDetail>>(route('GetJob'), { params: { id } })),

  /** The units the poster may hire for and the lookups of the form; `null` data when the poster may hire for no unit. */
  options: async (): Promise<ApiResult<JobOptions | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobOptions | null>>(route('GetJobOptions'))),

  /** Adds a job as a Draft; the answer's data is the new id (201). */
  create: async (input: JobInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveJob'), input)),

  /** Changes a Draft, Scheduled or Open job; the answer's data is its id. */
  update: async (input: JobUpdateInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('UpdateJob'), input)),

  /** Publishes a Draft or Scheduled job now (`publishAt` null or past) or schedules it. */
  publish: async (input: JobPublishInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('PublishJob'), input)),

  close: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('CloseJob'), { id })),

  reopen: async (input: JobReopenInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('ReopenJob'), input)),

  /** Copies a job as a new Draft; the answer's data is the new id (201). */
  duplicate: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('DuplicateJob'), { id })),

  /** Deletes a Draft. */
  remove: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(route('DeleteJob'), { params: { id } })),

  /** The cover photo as a file. */
  cover: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetJobCover'), { params: { id }, responseType: 'blob' }),

  uploadCover: async (jobId: number, file: File): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<number | null>>(route('SaveJobCover'), toFormData({ jobId, file }))),

  removeCover: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(route('DeleteJobCover'), { params: { id } })),

  /** The job-description PDF as a file. */
  file: async (id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetJobFile'), { params: { id }, responseType: 'blob' }),

  uploadFile: async (jobId: number, file: File): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<number | null>>(route('SaveJobFile'), toFormData({ jobId, file }))),

  removeFile: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<number | null>>(route('DeleteJobFile'), { params: { id } })),

  /** The logo of the poster's unit as a file (`Employer/GetEmployerLogo`): the picture of a job without a cover photo. */
  employerLogo: async (): Promise<Blob> =>
    await httpClient.get<Blob>(apiPath('jobPortal', 'Employer', 'GetEmployerLogo'), { responseType: 'blob' }),

  /** The application form of a job: its questions in order and whether it is locked. */
  applicationForm: async (id: number): Promise<ApiResult<JobApplicationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobApplicationForm>>(route('GetJobForm'), { params: { id } })),

  /** Replaces the questions of a job's form (ids of existing questions and options sent back). */
  saveApplicationForm: async (input: JobApplicationFormInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveJobForm'), input)),

  /** One page of the poster's form templates (the Load Template picker). */
  formTemplates: async (query: PageQuery): Promise<ApiResult<PagedResult<FormTemplateRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FormTemplateRow>>>(templateRoute('GetFormTemplates'), { params: query })),

  /** One form template with its questions. */
  formTemplate: async (id: number): Promise<ApiResult<FormTemplateDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FormTemplateDetail>>(templateRoute('GetFormTemplate'), { params: { id } })),

  /** Saves the builder's questions as a new template (Save As Template); the answer's data is the new id (201). */
  saveFormTemplate: async (input: FormTemplateInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(templateRoute('SaveFormTemplate'), input)),

  /** Who can see a job: Everyone or its places, the open-to-movers flag, whether the poster may choose any place, its groups and the group kinds offered (JP8). */
  audience: async (id: number): Promise<ApiResult<JobAudience>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobAudience>>(route('GetJobAudience'), { params: { id } })),

  /** Replaces the audience of a job (places and groups) and sets the open-to-movers flag. */
  saveAudience: async (input: JobAudienceInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SaveJobAudience'), input)),

  /** One page of the places the poster may choose of one kind (the place picker; a Parish Poster gets only the own place). */
  audiencePlaces: async (query: AudiencePlaceQuery): Promise<ApiResult<PagedResult<AudiencePlace>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AudiencePlace>>>(route('GetAudiencePlaces'), { params: query })),

  /** One page of the groups the poster may choose of one kind with choices (ministry bodies, congregations; JP8), searched by name, optionally in one diocese. */
  getAudienceGroups: async (query: AudienceGroupQuery): Promise<ApiResult<PagedResult<AudienceGroup>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AudienceGroup>>>(route('GetAudienceGroups'), { params: query })),

  /** The count of the job's applications per status (`Applicant/GetApplicantCounts`, JP5): the number on View Applicants. */
  applicantCounts: async (jobId: number): Promise<ApiResult<JobApplicantCounts>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<JobApplicantCounts>>(apiPath('jobPortal', 'Applicant', 'GetApplicantCounts'), { params: { jobId } })),
}
