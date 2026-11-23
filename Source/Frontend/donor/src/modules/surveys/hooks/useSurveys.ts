import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { surveyAnswerService } from '../services/surveyAnswerService'
import { surveyReportService } from '../services/surveyReportService'
import { surveyService } from '../services/surveyService'
import { surveyShareService } from '../services/surveyShareService'
import type {
  SurveyAnswerSaveInput, SurveyCreateInput, SurveyEventKey, SurveyListQuery, SurveyReportFilter, SurveyRespondentQuery, SurveySetting, SurveyShareInput,
  SurveySharePickerQuery, SurveyUpdateInput,
} from '../types/Survey.types'
import { toSurveyTokenInput } from '../utils/surveyUtils'

/** Query keys of the survey screens: one place, so a save, a delete or an upload reads every list again. */
export const surveyKeys = {
  all: ['surveys'] as const,
  list: (query: SurveyListQuery) => ['surveys', 'list', query] as const,
  eventPicker: () => ['surveys', 'event-picker'] as const,
  defaultEvents: (query: PageQuery) => ['surveys', 'default-events', query] as const,
  defaultSurvey: () => ['surveys', 'default'] as const,
  detail: (surveyId: number) => ['surveys', 'detail', surveyId] as const,
  setting: () => ['surveys', 'setting'] as const,
  forEvent: (eventId: number) => ['surveys', 'for-event', eventId] as const,
  mine: (query: PageQuery) => ['surveys', 'mine', query] as const,
  myAnswers: (key: SurveyEventKey) => ['surveys', 'my-answers', key] as const,
  reportSurveys: () => ['surveys', 'report', 'surveys'] as const,
  reportSummary: (filter: SurveyReportFilter) => ['surveys', 'report', 'summary', filter] as const,
  respondents: (query: SurveyRespondentQuery) => ['surveys', 'report', 'respondents', query] as const,
  share: ['surveys', 'share'] as const,
  shareDonors: (query: SurveySharePickerQuery) => ['surveys', 'share', 'donors', query] as const,
  shareGroups: (query: SurveySharePickerQuery) => ['surveys', 'share', 'groups', query] as const,
  /** Outside `all`: the names of a survey link before sign-in; the token is part of the key in memory only. */
  link: (token: string) => ['survey-link', token] as const,
  /** Outside `all`, so a save does not fetch the image files again; an upload invalidates the one image it replaced. */
  image: (surveyId: number) => ['survey-images', surveyId] as const,
}

//#region Builder (Admin, SuperAdmin)

/** One page of the organisation's event surveys. */
export const useSurveyList = (query: SurveyListQuery) =>
  useQuery({ queryKey: surveyKeys.list(query), queryFn: () => surveyService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The Events select of Create Survey; idle in edit mode. */
export const useSurveyEventPicker = (enabled: boolean) =>
  useQuery({ queryKey: surveyKeys.eventPicker(), queryFn: () => surveyService.eventPicker(), select: (result) => result.data, enabled })

/** One page of the events answered with the default survey (the Default Survey tab). */
export const useDefaultSurveyEvents = (query: PageQuery) =>
  useQuery({ queryKey: surveyKeys.defaultEvents(query), queryFn: () => surveyService.defaultSurveyEvents(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The default survey id (SuperAdmin); idle outside the Default Survey page. */
export const useDefaultSurveyKey = (enabled: boolean) =>
  useQuery({ queryKey: surveyKeys.defaultSurvey(), queryFn: () => surveyService.defaultSurvey(), select: (result) => result.data.surveyId, enabled })

/** A survey with its questions; idle without one. */
export const useSurvey = (surveyId: number | undefined) =>
  useQuery({ queryKey: surveyKeys.detail(surveyId ?? 0), queryFn: () => surveyService.byId(surveyId ?? 0), select: (result) => result.data, enabled: surveyId !== undefined })

/** The image of a survey; the page turns it into an object URL. Kept once fetched until an upload replaces it. */
export const useSurveyImage = (surveyId: number) =>
  useQuery({ queryKey: surveyKeys.image(surveyId), queryFn: () => surveyService.image(surveyId), retry: false, staleTime: Infinity })

/** Creates a survey and reads the lists again. */
export const useCreateSurvey = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: SurveyCreateInput) => surveyService.create(input), onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }) })
}

/** Updates a survey and reads the lists again. */
export const useUpdateSurvey = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: SurveyUpdateInput) => surveyService.update(input), onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }) })
}

/** Deletes a survey and reads the lists again. */
export const useDeleteSurvey = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (surveyId: number) => surveyService.remove(surveyId), onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }) })
}

/** Uploads the survey image; the image and the lists (`hasImage`) are read again. */
export const useUploadSurveyImage = () => {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ surveyId, file }: { surveyId: number; file: File }) => surveyService.uploadImage(surveyId, file),
    onSuccess: async (_result, { surveyId }) => {
      await client.invalidateQueries({ queryKey: surveyKeys.image(surveyId) })
      await client.invalidateQueries({ queryKey: surveyKeys.all })
    },
  })
}

/** The organisation's survey switches. */
export const useSurveySetting = () =>
  useQuery({ queryKey: surveyKeys.setting(), queryFn: () => surveyService.setting(), select: (result) => result.data })

/** Saves the survey switches. */
export const useSaveSurveySetting = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: SurveySetting) => surveyService.saveSetting(input), onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.setting() }) })
}

//#endregion

//#region Answering (Donor)

/** The survey an event offers the donor; idle without an event. */
export const useSurveyForEvent = (eventId: number | undefined) =>
  useQuery({ queryKey: surveyKeys.forEvent(eventId ?? 0), queryFn: () => surveyAnswerService.forEvent(eventId ?? 0), select: (result) => result.data, enabled: eventId !== undefined })

/** One page of the donor's answered surveys. */
export const useMySurveys = (query: PageQuery) =>
  useQuery({ queryKey: surveyKeys.mine(query), queryFn: () => surveyAnswerService.mine(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The donor's answers of one survey and event; idle without them. */
export const useMySurveyAnswers = (key: SurveyEventKey | undefined) =>
  useQuery({
    queryKey: surveyKeys.myAnswers(key ?? { surveyId: 0, eventId: 0 }),
    queryFn: () => surveyAnswerService.myAnswers(key ?? { surveyId: 0, eventId: 0 }),
    select: (result) => result.data,
    enabled: key !== undefined,
  })

/** Saves the donor's answers and reads his lists again. */
export const useSaveSurveyAnswers = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: SurveyAnswerSaveInput) => surveyAnswerService.save(input), onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }) })
}

//#endregion

//#region Reports (Admin, SuperAdmin)

/** The surveys of the report's Survey Name select. */
export const useReportSurveys = () =>
  useQuery({ queryKey: surveyKeys.reportSurveys(), queryFn: () => surveyReportService.surveys(), select: (result) => result.data })

/** The summary of a survey (its events and questions with the counts); idle without a survey. */
export const useSurveyReportSummary = (filter: SurveyReportFilter | undefined) =>
  useQuery({
    queryKey: surveyKeys.reportSummary(filter ?? { surveyId: 0 }),
    queryFn: () => surveyReportService.summary(filter ?? { surveyId: 0 }),
    select: (result) => result.data,
    enabled: filter !== undefined,
    placeholderData: keepPreviousData,
  })

/** One page of the respondents of a survey (a question, an option, an event). */
export const useSurveyRespondents = (query: SurveyRespondentQuery) =>
  useQuery({ queryKey: surveyKeys.respondents(query), queryFn: () => surveyReportService.respondents(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Downloads the report workbook; the page saves the file. */
export const useExportSurveyReport = () => useMutation({ mutationFn: (filter: SurveyReportFilter) => surveyReportService.export(filter) })

//#endregion

//#region Sharing (Admin; the link anonymous, then Donor)

/** One page of the donors not yet sent the survey (the Donors picker of Send Survey). */
export const useShareDonors = (query: SurveySharePickerQuery) =>
  useQuery({ queryKey: surveyKeys.shareDonors(query), queryFn: () => surveyShareService.donors(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the groups not yet sent the survey (the Groups picker of Send Survey). */
export const useShareGroups = (query: SurveySharePickerQuery) =>
  useQuery({ queryKey: surveyKeys.shareGroups(query), queryFn: () => surveyShareService.groups(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** Sends the survey and reads the pickers again (the recipients leave them). */
export const useShareSurvey = () => {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: SurveyShareInput) => surveyShareService.share(input), onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.share }) })
}

/** The names of a survey link; only before sign-in (a signed-in donor opens it at once). */
export const useSurveyLink = (token: string, enabled: boolean) =>
  useQuery({ queryKey: surveyKeys.link(token), queryFn: () => surveyShareService.resolve(toSurveyTokenInput(token)), select: (result) => result.data, enabled, retry: false })

/** Opens a survey link for the signed-in recipient. */
export const useOpenSurveyLink = () => useMutation({ mutationFn: (token: string) => surveyShareService.open(toSurveyTokenInput(token)) })

//#endregion
