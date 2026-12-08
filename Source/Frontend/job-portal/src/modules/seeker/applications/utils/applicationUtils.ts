import type { InfiniteData } from '@tanstack/react-query'
import type { ApiResult, PagedResult } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import type { FieldOption } from '@app/components/formControls'
import { formatDate, formatUtcDateTime, isoDatePart } from '@app/utilities/dateFormat'
import { formatUtcInstantInZone, timeZoneLabel } from '@app/utilities/timeZone'
import { emptyToUndefined, idToText, intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AnswerFormValues, AnswerView, ApplicationAnswerView, ApplyAnswerInput, ApplyFileAnswer, ApplyForm, ApplyFormValues, ApplyInput, ApplyQuestion, ApplyResume, MyApplicationFilters,
  AnotherTimeFormValues, InterviewAnswerInput, MessageFormValues, MessageInput, MessageRow, MyApplicationRow, MyApplicationsQuery, SeekerInterview, SeekerInterviewView,
} from '../types/Application.types'
import {
  ANSWER_KIND, APPLICATION_KIND, APPLICATION_STATUS_OPTIONS, APPLY_LIMITS, FIELD_MODE, INTERVIEW_MODE_ONLINE, INTERVIEW_MODE_OPTIONS, INTERVIEW_STATUS, INTERVIEW_STATUS_OPTIONS, RESUME_SOURCE,
  answerKey,
} from '../validators/Application.validator'

/**
 * The routes of the module: Apply (the job id in `location.state`), My Applications and the application detail (the id in `location.state`, rule F-22). The
 * job page belongs to the job-search module and keeps its id in the address (`/job?id=12`, PHASE.md D4-7); it is opened by route only.
 */
export const APPLICATION_PATHS = Object.freeze({ apply: '/apply-job', list: '/applications', details: '/application-details', job: '/job', profile: '/profile' } as const)

/** The address of a job page (`/job?id=12`). */
export const jobPagePath = (jobId: number): string => `${APPLICATION_PATHS.job}?id=${idToText(jobId)}`

/** A positive id read from a `location.state` field (`{ jobId }`, `{ id }`), or `undefined`. */
export const idFromState = (state: unknown, field: 'id' | 'jobId'): number | undefined => {
  if (typeof state !== 'object' || state === null || !(field in state)) return undefined
  const value: unknown = (state as Record<string, unknown>)[field]
  return typeof value === 'number' ? toPositiveInt(String(value)) : undefined
}

//#region Apply
/** The words of the résumé choice. */
const RESUME_SOURCE_LABELS: Readonly<Record<string, string>> = Object.freeze({
  [RESUME_SOURCE.library]: 'From My Résumés',
  [RESUME_SOURCE.upload]: 'Upload A File',
  [RESUME_SOURCE.none]: 'No Résumé',
})

/** The choices of the résumé: the library (when it holds a résumé), an upload, and None when the résumé is optional. */
export const resumeSourceOptions = (form: ApplyForm): FieldOption[] => [
  ...(form.resumes.length > 0 ? [RESUME_SOURCE.library] : []),
  RESUME_SOURCE.upload,
  ...(form.resumeMode === FIELD_MODE.optional ? [RESUME_SOURCE.none] : []),
].map((value) => ({ value, label: RESUME_SOURCE_LABELS[value] ?? value }))

/** The options of the library résumé select (the default one marked). */
export const resumeOptions = (resumes: readonly ApplyResume[]): FieldOption[] =>
  resumes.map((resume) => ({ value: idToText(resume.id), label: resume.isDefault ? `${resume.name} (Default)` : resume.name }))

/** An empty answer. */
const emptyAnswer = (): AnswerFormValues => ({ text: '', choice: '', optionIds: [], files: [] })

/** A new Apply form: the default résumé of the library (else an upload when the résumé is required, else none) and every answer empty. */
export const emptyApplyForm = (form: ApplyForm): ApplyFormValues => {
  const resume = form.resumes.find((item) => item.isDefault) ?? form.resumes[0]
  let resumeSource: string = RESUME_SOURCE.none
  if (form.resumeMode !== FIELD_MODE.hidden) resumeSource = resume ? RESUME_SOURCE.library : form.resumeMode === FIELD_MODE.required ? RESUME_SOURCE.upload : RESUME_SOURCE.none
  return {
    resumeSource,
    resumeId: resume ? idToText(resume.id) : '',
    resumeFiles: [],
    coverLetter: '',
    answers: Object.fromEntries(form.questions.map((question) => [answerKey(question.id), emptyAnswer()])),
  }
}

/** True when a question's answer is kept as one chosen option (Yes / No, Single Choice). */
export const isSingleChoice = (question: Pick<ApplyQuestion, 'kind'>): boolean => question.kind === ANSWER_KIND.yesNo || question.kind === ANSWER_KIND.singleChoice

/** The options of a choice question. */
export const questionOptions = (question: ApplyQuestion): FieldOption[] => question.options.map((option) => ({ value: idToText(option.id), label: option.text }))

/** The option ids of the form as numbers (a value that is not a positive whole number is left out). */
const toOptionIds = (values: readonly string[]): number[] => values.flatMap((value) => {
  const id = toPositiveInt(value)
  return id === undefined ? [] : [id]
})

/** The answer of a question for the `answers` JSON part, or `undefined` when it is left empty (a File answer is sent as a file part instead). */
const toAnswerInput = (question: ApplyQuestion, answer: AnswerFormValues): ApplyAnswerInput | undefined => {
  if (question.kind === ANSWER_KIND.file) return undefined
  if (isSingleChoice(question)) return answer.choice === '' ? undefined : { questionId: question.id, value: null, optionIds: toOptionIds([answer.choice]) }
  if (question.kind === ANSWER_KIND.multipleChoice) return answer.optionIds.length === 0 ? undefined : { questionId: question.id, value: null, optionIds: toOptionIds(answer.optionIds) }
  const text = emptyToUndefined(answer.text)
  return text === undefined ? undefined : { questionId: question.id, value: text, optionIds: [] }
}

/** The body of an application: the résumé by its source and mode, the cover letter unless hidden, the answers and the file answers by question id. */
export const toApplyInput = (form: ApplyForm, v: ApplyFormValues): ApplyInput => {
  const resumeShown = form.resumeMode !== FIELD_MODE.hidden
  const answers = form.questions.flatMap((question) => {
    const input = toAnswerInput(question, v.answers[answerKey(question.id)] ?? emptyAnswer())
    return input ? [input] : []
  })
  const files = form.questions.flatMap((question): ApplyFileAnswer[] => {
    const file = question.kind === ANSWER_KIND.file ? v.answers[answerKey(question.id)]?.files[0] : undefined
    return file ? [{ questionId: question.id, file }] : []
  })
  return {
    jobId: form.jobId,
    resumeId: resumeShown && v.resumeSource === RESUME_SOURCE.library ? toPositiveInt(v.resumeId) ?? null : null,
    resumeFile: resumeShown && v.resumeSource === RESUME_SOURCE.upload ? v.resumeFiles[0] ?? null : null,
    coverLetter: form.coverLetterMode === FIELD_MODE.hidden ? null : emptyToUndefined(v.coverLetter) ?? null,
    answers,
    files,
  }
}

/** The text limit of a text question's control. */
export const answerMaxLength = (kind: number): number | undefined => {
  if (kind === ANSWER_KIND.shortText) return APPLY_LIMITS.shortText
  if (kind === ANSWER_KIND.longText) return APPLY_LIMITS.longText
  if (kind === ANSWER_KIND.link) return APPLY_LIMITS.link
  return undefined
}

/** The Title Case label of each missing profile item code (the API's codes, JP3 D3-6). */
const MISSING_LABELS: Readonly<Record<string, string>> = Object.freeze({
  headline: 'Headline', about: 'About', experience: 'Experience', experiences: 'Experience', education: 'Education', skills: 'At Least 3 Skills', skill: 'At Least 3 Skills',
  languages: 'Language', language: 'Language', resume: 'Résumé', resumes: 'Résumé', preferences: 'Job Preferences', preference: 'Job Preferences',
})

/** The labels of the missing profile items; an unknown code is shown as sent. */
export const missingItemLabels = (codes: readonly string[]): string[] =>
  [...new Set(codes.map((code) => MISSING_LABELS[code.replace(/[^A-Za-z]/g, '').toLowerCase()] ?? code))]

/** The tone of the completeness bar: success when complete, primary while on the way, warning while low. */
export const completenessTone = (percent: number): 'success' | 'primary' | 'warning' => {
  if (percent >= 100) return 'success'
  return percent >= 50 ? 'primary' : 'warning'
}
//#endregion

//#region List
/** The filter of a new list: every status. */
export const INITIAL_APPLICATION_FILTERS: MyApplicationFilters = Object.freeze({ status: '' })

/** The table state with the page size within the API's maximum (50). */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, APPLY_LIMITS.pageSizeMax) })

/** The query of My Applications. */
export const toMyApplicationsQuery = (filters: MyApplicationFilters, state: TableState): MyApplicationsQuery => ({
  status: toPositiveInt(filters.status),
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, APPLY_LIMITS.pageSizeMax),
})

/** The id of a row of the list: the kind and the application or job id (`1-12`, `2-40`). */
export const applicationRowId = (row: MyApplicationRow): string => `${idToText(row.kind)}-${idToText(row.applicationId ?? row.jobId)}`

/** True when the row is an application in Job Portal (it has a detail page). */
export const isJobPortalApplication = (row: MyApplicationRow): boolean => row.kind === APPLICATION_KIND.jobPortal && row.applicationId !== null

/** The word of a status (`Applied` ... `Withdrawn`), or `''`. */
export const applicationStatusName = (status: number | null): string => APPLICATION_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of a status. */
export const applicationStatusTone = (status: number | null): 'neutral' | 'info' | 'success' | 'warning' | 'primary' => {
  if (status === 2) return 'info'
  if (status === 3) return 'success'
  if (status === 4) return 'warning'
  if (status === 5) return 'neutral'
  return 'primary'
}

/** The word of a row's kind. */
export const applicationKindName = (row: MyApplicationRow): string => (row.kind === APPLICATION_KIND.website ? "On Employer's Website" : 'In Job Portal')
//#endregion

//#region Detail
/** A UTC instant as display text. */
export const instantText = (value: string | null | undefined): string => formatUtcDateTime(value)

/** The answer of a question as one line of text: the value (a date shown as a date), the chosen options or the file name; `''` when not answered. */
const answerText = (answer: ApplicationAnswerView): string => {
  if (answer.kind === ANSWER_KIND.file) return answer.fileName ?? ''
  if (answer.options.length > 0) return answer.options.join(', ')
  if (answer.kind === ANSWER_KIND.date) {
    const part = isoDatePart(answer.value)
    return part === '' ? '' : formatDate(part)
  }
  return answer.value ?? ''
}

/** The answers as the detail page lists them. */
export const toAnswerViews = (answers: readonly ApplicationAnswerView[]): AnswerView[] =>
  answers.map((answer, index) => ({ key: `${String(index + 1)}-${answer.questionText}`, question: joinFilled([`${String(index + 1)}.`, answer.questionText], ' '), answer: answerText(answer) }))
//#endregion

//#region Messages and interviews (JP5)
/** The HTTP status of an interview that can no longer be answered (D5-10). */
const CONFLICT_STATUS = 409

/** True when a call was refused because the interview changed since it was read (409): the dialog closes and the page reads it again. */
export const isConflict = (error: unknown): boolean => error instanceof ApiError && error.status === CONFLICT_STATUS

/** An empty composer. */
export const EMPTY_MESSAGE: MessageFormValues = Object.freeze({ body: '' })

/** The body of a message. */
export const toMessageInput = (applicationId: number, v: MessageFormValues): MessageInput => ({ applicationId, body: v.body.trim() })

/** The loaded pages of the thread as one list, oldest first (the API sends newest first). */
export const threadMessages = (data: InfiniteData<ApiResult<PagedResult<MessageRow>>> | undefined): MessageRow[] =>
  (data?.pages ?? []).flatMap((page) => page.data.items).slice().reverse()

/** The line over a message: who wrote it and when. */
export const messageHeading = (message: MessageRow): string => joinFilled([message.senderName, instantText(message.sentAt)], ' | ')

/** An empty Ask For Another Time form. */
export const EMPTY_ANOTHER_TIME: AnotherTimeFormValues = Object.freeze({ note: '' })

/** The body of Ask For Another Time. */
export const toAnotherTimeInput = (interviewId: number, v: AnotherTimeFormValues): InterviewAnswerInput => ({ interviewId, note: v.note.trim() })

/** The word of an interview status. */
export const interviewStatusName = (status: number): string => INTERVIEW_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of an interview status. */
export const interviewStatusTone = (status: number): 'info' | 'success' | 'warning' | 'neutral' => {
  if (status === INTERVIEW_STATUS.accepted) return 'success'
  if (status === INTERVIEW_STATUS.anotherTimeAsked) return 'warning'
  if (status === INTERVIEW_STATUS.canceled) return 'neutral'
  return 'info'
}

/** An interview as the list shows it: the start in its zone and in the seeker's own, the length, mode, place or link and the notes. */
export const toSeekerInterviewView = (interview: SeekerInterview): SeekerInterviewView => ({
  id: interview.id,
  title: `${formatUtcInstantInZone(interview.startsAt, interview.timeZoneId)} ${timeZoneLabel(interview.timeZoneId)}`,
  status: interview.status,
  facts: [
    { key: 'YourTime', label: 'Your Time', value: instantText(interview.startsAt) },
    { key: 'Length', label: 'Length', value: `${intToText(interview.durationMinutes)} minutes` },
    { key: 'Mode', label: 'Mode', value: INTERVIEW_MODE_OPTIONS.find((option) => option.value === idToText(interview.mode))?.label ?? '' },
    { key: 'Place', label: interview.mode === INTERVIEW_MODE_ONLINE ? 'Meeting Link' : 'Place', value: interview.meetingLink ?? interview.location ?? '' },
    { key: 'Note', label: 'Employer Note', value: interview.note ?? '' },
    { key: 'AnswerNote', label: 'Your Note', value: interview.answerNote ?? '' },
    { key: 'CancelNote', label: 'Cancel Note', value: interview.cancelNote ?? '' },
  ].filter((fact) => fact.value !== ''),
  canAnswer: interview.canAnswer,
})
//#endregion
