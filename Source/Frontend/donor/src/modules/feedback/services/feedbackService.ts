import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  FeedbackDonor, FeedbackDonorSummary, FeedbackEvent, FeedbackListQuery, FeedbackOrganization, FeedbackReplyInput, FeedbackSaveInput, FeedbackSaved,
  MyFeedback, MyFeedbackQuery, OrganizationFeedback,
} from '../types/Feedback.types'

const route = (action: string) => apiPath('donor', 'Feedback', action)

/**
 * The feedback calls of the Donor API (`FeedbackController`, phase 5 slice A): the donor posts feedback to one of his organisations and reads his
 * own, the Admin reads his organisation's feedback per donor and replies. The caller, his organisation and role come from the token; growing
 * lists are paged on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const feedbackService = {
  /** The donor's organisations with his feedback counts (0/0 included), by name. */
  myOrganizations: async (): Promise<ApiResult<FeedbackOrganization[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FeedbackOrganization[]>>(route('GetMyOrganizations'))),

  /** The fund-raising events of an organisation: the donor names one of his; for the Admin the parameter is ignored (his organisation). */
  events: async (organizationId?: number): Promise<ApiResult<FeedbackEvent[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FeedbackEvent[]>>(route('GetEvents'), { params: { organizationId } })),

  /** One page of the donor's own feedback, newest first (`sortBy` `posted`). */
  mine: async (query: MyFeedbackQuery): Promise<ApiResult<PagedResult<MyFeedback>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyFeedback>>>(route('GetMine'), { params: query })),

  /** Posts a feedback ("Saved Successfully."). */
  save: async (input: FeedbackSaveInput): Promise<ApiResult<FeedbackSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<FeedbackSaved>>(route('Save'), input)),

  /** One page of the donor cards of the Admin's organisation in the filter (`sortBy` `name` / `total`). */
  donorSummary: async (query: FeedbackListQuery): Promise<ApiResult<PagedResult<FeedbackDonorSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<FeedbackDonorSummary>>>(route('GetDonorSummary'), { params: query })),

  /** One page of the organisation's feedback in the filter (one donor with `donorId`), newest first (`sortBy` `posted` / `donor`). */
  list: async (query: FeedbackListQuery): Promise<ApiResult<PagedResult<OrganizationFeedback>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<OrganizationFeedback>>>(route('GetList'), { params: query })),

  /** The donors who posted feedback to the Admin's organisation. */
  donors: async (): Promise<ApiResult<FeedbackDonor[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<FeedbackDonor[]>>(route('GetDonors'))),

  /** Replies to a feedback ("Replied Successfully."; 409 when it is already replied). */
  reply: async (input: FeedbackReplyInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<unknown>>(route('Reply'), input)),
}
