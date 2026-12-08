import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  ApplicantCounts, ApplicantDetail, ApplicantJobOption, ApplicantJobQuery, ApplicantNoteInput, ApplicantQuery, ApplicantRow, ApplicantStatusInput, InterviewCancelInput, InterviewInput,
  MessageInput, MessageQuery, MessageRow, NewIdAnswer,
} from '../types/Applicant.types'

const route = (action: string) => apiPath('jobPortal', 'Applicant', action)

/**
 * The applicants of the poster's unit (Job Portal API, `ApplicantController`, poster accounts only; the unit is the token account's, PHASE.md JP5 D5-1): the
 * counts and the list of a job, one applicant (sets "viewed"), the files, the status changes and notes, the thread and the interviews. An application, job,
 * file or interview outside the unit answers 404. The job picker reads the unit's jobs through `Job/GetMyJobs`.
 */
export const applicantService = {
  /** The unit's jobs for the job picker (title search on the server). */
  jobs: async (query: ApplicantJobQuery): Promise<ApiResult<PagedResult<ApplicantJobOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ApplicantJobOption>>>(apiPath('jobPortal', 'Job', 'GetMyJobs'), { params: query })),

  /** The job's title, state and openings and the count per status. */
  counts: async (jobId: number): Promise<ApiResult<ApplicantCounts>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ApplicantCounts>>(route('GetApplicantCounts'), { params: { jobId } })),

  /** One page of a job's applicants. */
  list: async (query: ApplicantQuery): Promise<ApiResult<PagedResult<ApplicantRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ApplicantRow>>>(route('GetApplicants'), { params: query })),

  /** One applicant (the snapshot as sent; a withdrawn one without it); the first open marks it viewed. */
  detail: async (id: number): Promise<ApiResult<ApplicantDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ApplicantDetail>>(route('GetApplicant'), { params: { id } })),

  /** The résumé copy or a file answer as a file (an attachment). */
  file: async (applicationId: number, fileId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetApplicantFile'), { params: { applicationId, fileId }, responseType: 'blob' }),

  /** Moves the application to another status; 409 when it changed since it was read, the change is not allowed or it was withdrawn. */
  changeStatus: async (input: ApplicantStatusInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('ChangeApplicantStatus'), input)),

  /** Adds a private note (201 with the new id). */
  addNote: async (input: ApplicantNoteInput): Promise<ApiResult<NewIdAnswer | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<NewIdAnswer | null>>(route('AddApplicantNote'), input)),

  /** One page of the thread, newest first; marks the applicant's messages read. */
  messages: async (query: MessageQuery): Promise<ApiResult<PagedResult<MessageRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MessageRow>>>(route('GetApplicantMessages'), { params: query })),

  /** Sends a message to the applicant (201); 409 withdrawn, 429 too many. */
  sendMessage: async (input: MessageInput): Promise<ApiResult<NewIdAnswer | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<NewIdAnswer | null>>(route('SendApplicantMessage'), input)),

  /** Proposes an interview to a shortlisted applicant (201); 409 when one is already waiting for an answer. */
  proposeInterview: async (input: InterviewInput): Promise<ApiResult<NewIdAnswer | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<NewIdAnswer | null>>(route('ProposeInterview'), input)),

  /** Cancels a Proposed or Accepted interview that has not started. */
  cancelInterview: async (input: InterviewCancelInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('CancelInterview'), input)),
}
