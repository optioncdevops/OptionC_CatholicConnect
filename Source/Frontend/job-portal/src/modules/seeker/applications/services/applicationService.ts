import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  ApplyAnswer, ApplyForm, ApplyInput, InterviewAnswerInput, MessageInput, MessageQuery, MessageRow, MyApplicationDetail, MyApplicationRow, MyApplicationsQuery, NewIdAnswer,
} from '../types/Application.types'

const route = (action: string) => apiPath('jobPortal', 'Application', action)

/**
 * The signed-in Job Seeker's applications (Job Portal API, `ApplicationController`, Job Seeker accounts only; the account is the token's): the apply form
 * of a job, Easy Apply (multipart), My Applications (both kinds, paged), one application and Withdraw. A job the seeker may not see, or another account's
 * application, answers 404. JP5: the messages with the employer and the answers to an interview proposal (Accept, Ask For Another Time).
 */
export const applicationService = {
  /** The apply form of a job: modes, questions, the seeker's résumés, the profile completeness and whether the seeker already applied. */
  applyForm: async (jobId: number): Promise<ApiResult<ApplyForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ApplyForm>>(route('GetApplyForm'), { params: { jobId } })),

  /**
   * Sends an application (multipart, PHASE.md D4-8): `jobId`, `resumeId` or `resumeFile`, `coverLetter`, `answers` (JSON) and the file answers as
   * `answerFiles` with `answerFileQuestionIds` in the same order. 201 with the new id; 409 already applied, 413 too large, 415 a file type, 422 a rule.
   */
  apply: async (input: ApplyInput): Promise<ApiResult<ApplyAnswer | null>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<ApplyAnswer | null>>(route('Apply'), toFormData({
      jobId: input.jobId,
      resumeId: input.resumeId,
      resumeFile: input.resumeFile,
      coverLetter: input.coverLetter,
      answers: JSON.stringify(input.answers),
      answerFiles: input.files.map((answer) => answer.file),
      answerFileQuestionIds: input.files.map((answer) => answer.questionId),
    }))),

  /** One page of My Applications (both kinds), newest first. */
  list: async (query: MyApplicationsQuery): Promise<ApiResult<PagedResult<MyApplicationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyApplicationRow>>>(route('GetMyApplications'), { params: query })),

  detail: async (id: number): Promise<ApiResult<MyApplicationDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyApplicationDetail>>(route('GetMyApplication'), { params: { id } })),

  /** Withdraws an application while it is Applied or Shortlisted (409 otherwise). */
  withdraw: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('WithdrawApplication'), undefined, { params: { id } })),

  /** One page of the thread, newest first; marks the employer's messages read. */
  messages: async (query: MessageQuery): Promise<ApiResult<PagedResult<MessageRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MessageRow>>>(route('GetApplicationMessages'), { params: query })),

  /** Sends a message to the employer (201); 409 withdrawn or wait for a reply, 429 too many. */
  sendMessage: async (input: MessageInput): Promise<ApiResult<NewIdAnswer | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<NewIdAnswer | null>>(route('SendApplicationMessage'), input)),

  /** Accepts a proposed interview; 409 when it can no longer be answered. */
  acceptInterview: async (id: number): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('AcceptInterview'), undefined, { params: { id } })),

  /** Asks the employer for another time; 409 when it can no longer be answered. */
  askAnotherTime: async (input: InterviewAnswerInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('AskAnotherTime'), input)),
}
