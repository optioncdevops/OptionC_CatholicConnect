import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  DefaultSurveyEvent, DefaultSurveyKey, SurveyCreateInput, SurveyDetail, SurveyEventOption, SurveyListQuery, SurveySaved, SurveySetting, SurveySummary,
  SurveyUpdateInput,
} from '../types/Survey.types'

const route = (action: string) => apiPath('donor', 'Survey', action)
const settingRoute = (action: string) => apiPath('donor', 'SurveySetting', action)

/**
 * The survey builder calls of the Donor API (`SurveyController`, Admin, his organisation's default survey included) and Survey Settings
 * (`SurveySettingController`, Admin), phase 5 slice B. The caller, his organisation and role come from the token; lists are paged on the server
 * (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except `image`, which is the image file itself.
 */
export const surveyService = {
  /** One page of the organisation's event surveys (`sortBy` `title` / `event` / `created`; search the title). */
  list: async (query: SurveyListQuery): Promise<ApiResult<PagedResult<SurveySummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveySummary>>>(route('GetList'), { params: query })),

  /** The organisation's events without a live survey (the Events select of Create Survey). */
  eventPicker: async (): Promise<ApiResult<SurveyEventOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyEventOption[]>>(route('GetEventPicker'))),

  /** One page of the organisation's events answered with the default survey (search the event name). */
  defaultSurveyEvents: async (query: PageQuery): Promise<ApiResult<PagedResult<DefaultSurveyEvent>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DefaultSurveyEvent>>>(route('GetDefaultSurveyEvents'), { params: query })),

  /** The organisation's default survey id (Admin; 0 while none exists). */
  defaultSurvey: async (): Promise<ApiResult<DefaultSurveyKey>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DefaultSurveyKey>>(route('GetDefault'))),

  /** A survey with its questions and options. */
  byId: async (surveyId: number): Promise<ApiResult<SurveyDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyDetail>>(route('GetById'), { params: { surveyId } })),

  /** Creates an event survey, or the organisation's default survey without an event (Admin) ("Saved Successfully."). */
  create: async (input: SurveyCreateInput): Promise<ApiResult<SurveySaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SurveySaved>>(route('Create'), input)),

  /** Updates a survey: the title and the questions in display order ("Updated Successfully."). */
  update: async (input: SurveyUpdateInput): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(route('Update'), input)),

  /** Deletes a survey no donor answered ("Deleted Successfully."; 409 once answered). */
  remove: async (surveyId: number): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<unknown>>(route('Delete'), { params: { surveyId } })),

  /** Uploads the survey image (multipart fields `surveyId` and `file`; PNG, JPG or GIF, at most 1 MB), replacing the previous one. */
  uploadImage: async (surveyId: number, file: File): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.upload<ApiResponse<unknown>>(route('UploadImage'), toFormData({ surveyId, file }))),

  /** The image of a survey (it needs the bearer token, so an `<img src>` cannot fetch it). */
  image: async (surveyId: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetImage'), { params: { surveyId }, responseType: 'blob', skipRetry: true }),

  /** The organisation's survey switches. */
  setting: async (): Promise<ApiResult<SurveySetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveySetting>>(settingRoute('Get'))),

  /** Saves the survey switches (exactly one enabled; "Updated Successfully."). */
  saveSetting: async (input: SurveySetting): Promise<ApiResult<unknown>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<unknown>>(settingRoute('Save'), input)),
}
