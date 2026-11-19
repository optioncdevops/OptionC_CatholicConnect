import type { PageQuery } from '@app/api/unwrapEnvelope'

//#region Lists of the pickers

/** One organisation of the donor (`Feedback/GetMyOrganizations`), with the count of his feedback there and how many were replied. */
export interface FeedbackOrganization {
  organizationId: number
  organizationName: string
  totalCount: number
  respondedCount: number
}

/** One fund-raising event of an organisation (`Feedback/GetEvents`). */
export interface FeedbackEvent {
  eventId: number
  eventName: string
}

/** One donor who posted feedback to the Admin's organisation (`Feedback/GetDonors`). */
export interface FeedbackDonor {
  donorId: number
  donorName: string
}

//#endregion

//#region Feedback rows

/** The columns every feedback row shows: type, text, when it was posted and the reply (null until replied). */
export interface FeedbackBase {
  feedbackId: number
  /** The event the feedback is about, or null for the organisation itself. */
  eventName: string | null
  /** 1 Appreciation, 2 Improvement, 3 Positive Notes. */
  feedbackTypeId: number
  feedbackTypeName: string
  feedback: string
  /** ISO date-time. */
  postedOn: string
  response: string | null
  respondedByName: string | null
  respondedOn: string | null
}

/** One feedback of the signed-in donor (`Feedback/GetMine`). */
export interface MyFeedback extends FeedbackBase {
  organizationId: number
  organizationName: string
}

/** One feedback of the Admin's organisation (`Feedback/GetList`). */
export interface OrganizationFeedback extends FeedbackBase {
  donorId: number
  postedByName: string
  /** The Admin may still reply (no reply yet). */
  canReply: boolean
}

/** One donor card of the Admin page (`Feedback/GetDonorSummary`). */
export interface FeedbackDonorSummary {
  donorId: number
  donorName: string
  totalCount: number
  respondedCount: number
}

//#endregion

//#region Queries and inputs

/** The paged query of the donor's own feedback, for one organisation. */
export interface MyFeedbackQuery extends PageQuery {
  organizationId?: number
}

/** The filters of the Admin page as the API reads them (dates `yyyy-MM-dd`). */
export interface FeedbackFilter {
  donorId?: number
  eventId?: number
  feedbackTypeId?: number
  startDate?: string
  endDate?: string
}

/** The paged query of the donor cards and of one donor's feedback (Admin). */
export interface FeedbackListQuery extends PageQuery, FeedbackFilter {}

/** The body of `Feedback/Save`. */
export interface FeedbackSaveInput {
  organizationId: number
  eventId: number | null
  feedbackTypeId: number
  feedback: string
}

/** The answer of `Feedback/Save`. */
export interface FeedbackSaved {
  outcome: number
  feedbackId: number
}

/** The body of `Feedback/Reply`. */
export interface FeedbackReplyInput {
  feedbackId: number
  response: string
}

//#endregion

//#region Form values

/** The values of the Add Feedback form (ids as the selects hold them). */
export interface FeedbackFormValues {
  organizationId: string
  eventId: string
  feedbackTypeId: string
  feedback: string
}

/** The values of the reply form. */
export interface FeedbackReplyFormValues {
  response: string
}

/** The filters of the Admin page as the controls hold them (`''` = All). */
export interface FeedbackFilterValues {
  donorId: string
  eventId: string
  feedbackTypeId: string
  startDate: string
  endDate: string
}

//#endregion
