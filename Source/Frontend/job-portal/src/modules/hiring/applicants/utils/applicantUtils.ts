import type { InfiniteData } from '@tanstack/react-query'
import type { ApiResult, PagedResult } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import { ApiError } from '@app/config/httpClient'
import type { FieldOption } from '@app/components/formControls'
import type { RowListItem } from '@app/components/workspace'
import { formatDate, formatUtcDateTime, isoDatePart, monthName, todayIsoDate } from '@app/utilities/dateFormat'
import { formatFileSize } from '@app/utilities/fileSize'
import { USA_TIME_ZONES, browserTimeZoneId, formatUtcInstantInZone, isKnownTimeZone, timeZoneLabel } from '@app/utilities/timeZone'
import { emptyToUndefined, idToText, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ApplicantAnswer, ApplicantAnswerView, ApplicantCounts, ApplicantDetail, ApplicantFilters, ApplicantHistoryItem, ApplicantInterview, ApplicantJobOption, ApplicantJobQuery, ApplicantNote,
  ApplicantNoteInput, ApplicantQuery, ApplicantRow, ApplicantStatusInput, InterviewCancelInput, InterviewFormValues, InterviewInput, InterviewView, MessageFormValues, MessageInput,
  MessageRow, NoteFormValues, ProfileSnapshot, StatusChangeTarget,
} from '../types/Applicant.types'
import {
  ACTIVE_TAB, APPLICANT_STATUS, APPLICANT_STATUS_OPTIONS, DEFAULT_APPLICANT_SORT, HIRING_LIMITS, INTERVIEW_MODE, INTERVIEW_MODE_OPTIONS, INTERVIEW_STATUS, INTERVIEW_STATUS_OPTIONS, QUESTION_KIND_DATE,
} from '../validators/Applicant.validator'

/** The routes of the module: Applicants (the job id in `location.state`) and the applicant details (the application id in `location.state`, rule F-22). */
export const APPLICANT_PATHS = Object.freeze({ list: '/applicants', details: '/applicant-details' } as const)

/** A positive id read from a `location.state` field (`{ jobId }`, `{ id }`), or `undefined`. */
export const idFromState = (state: unknown, field: 'id' | 'jobId'): number | undefined => {
  if (typeof state !== 'object' || state === null || !(field in state)) return undefined
  const value: unknown = (state as Record<string, unknown>)[field]
  return typeof value === 'number' ? toPositiveInt(String(value)) : undefined
}

/** The HTTP status of a race or a state that changed (D5-6, D5-10). */
const CONFLICT_STATUS = 409

/** True when a call was refused because the application or interview changed since it was read (409): the page shows the API's message and reads it again. */
export const isConflict = (error: unknown): boolean => error instanceof ApiError && error.status === CONFLICT_STATUS

/** The word of a status (`Applied` ... `Withdrawn`), or `''`. */
export const applicantStatusName = (status: number | null | undefined): string => APPLICANT_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of a status (as My Applications). */
export const applicantStatusTone = (status: number | null | undefined): 'neutral' | 'info' | 'success' | 'warning' | 'primary' => {
  if (status === APPLICANT_STATUS.shortlisted) return 'info'
  if (status === APPLICANT_STATUS.selected) return 'success'
  if (status === APPLICANT_STATUS.notSelected) return 'warning'
  if (status === APPLICANT_STATUS.withdrawn) return 'neutral'
  return 'primary'
}

/** A UTC instant as display text in the viewer's zone (`-` when empty). */
export const instantText = (value: string | null | undefined): string => formatUtcDateTime(value)

//#region List
/** The filters of a new list: the active applications, newest first. */
export const INITIAL_APPLICANT_FILTERS: ApplicantFilters = Object.freeze({ statusTab: ACTIVE_TAB, notQualified: '', notViewed: '', sortBy: DEFAULT_APPLICANT_SORT })

/** The table state with the page size within the API's maximum (50). */
export const withinPageSize = (state: TableState): TableState => ({ ...state, pageSize: Math.min(state.pageSize, HIRING_LIMITS.pageSizeMax) })

/** The query of Applicants: the job, the tab (none = active), the filters, the trimmed search (at most 100 characters) and the page. */
export const toApplicantQuery = (jobId: number, filters: ApplicantFilters, state: TableState): ApplicantQuery => ({
  jobId,
  status: filters.statusTab === ACTIVE_TAB ? undefined : toPositiveInt(filters.statusTab),
  notQualified: filters.notQualified === '' ? undefined : filters.notQualified === 'true',
  notViewed: filters.notViewed === 'true' ? true : undefined,
  search: emptyToUndefined(state.search)?.slice(0, HIRING_LIMITS.search),
  pageNumber: state.pageIndex + 1,
  pageSize: Math.min(state.pageSize, HIRING_LIMITS.pageSizeMax),
  sortBy: filters.sortBy,
})

/** The count of one status (0 when the API sent none). */
const countOf = (counts: ApplicantCounts | undefined, status: number): number => counts?.counts.find((item) => item.status === status)?.count ?? 0

/** The status tabs: Active (statuses 1 to 4), then each status, with their counts. */
export const statusTabs = (counts: ApplicantCounts | undefined): { key: string; id: string; label: string; badge: string }[] => {
  const active = [APPLICANT_STATUS.applied, APPLICANT_STATUS.shortlisted, APPLICANT_STATUS.selected, APPLICANT_STATUS.notSelected].reduce((sum, status) => sum + countOf(counts, status), 0)
  return [
    { key: ACTIVE_TAB, id: 'tabApplicantsActive', label: 'Active', badge: intToText(active) },
    ...APPLICANT_STATUS_OPTIONS.map((option) => ({
      key: option.value,
      id: `tabApplicants${option.label.replace(/\s/g, '')}`,
      label: option.label,
      badge: intToText(countOf(counts, toPositiveInt(option.value) ?? 0)),
    })),
  ]
}

/** "n of m" openings filled (Selected against the job's openings; Selected may exceed them, D5-5). */
export const openingsFilledText = (counts: ApplicantCounts): string => `${intToText(countOf(counts, APPLICANT_STATUS.selected))} of ${intToText(counts.openings)}`

/** The query of the job picker: the title search, newest first. */
export const toJobPickerQuery = (search: string): ApplicantJobQuery => ({ pageNumber: 1, pageSize: HIRING_LIMITS.jobPickerSize, search: emptyToUndefined(search), sortBy: 'CreatedAt', sortDescending: true })

/** The options of the job picker; the chosen job is kept as an option when the search does not list it (its title from the counts). */
export const jobPickerOptions = (jobs: readonly ApplicantJobOption[] | undefined, chosen: ApplicantCounts | undefined): FieldOption[] => {
  const options = (jobs ?? []).map((job) => ({ value: idToText(job.id), label: job.title }))
  if (chosen && !options.some((option) => option.value === idToText(chosen.jobId))) options.unshift({ value: idToText(chosen.jobId), label: chosen.jobTitle })
  return options
}

/** The row id of the table. */
export const applicantRowId = (row: ApplicantRow): string => idToText(row.applicationId)

/** True when the row is a withdrawn application (D5-15: name and times only). */
export const isWithdrawnRow = (row: ApplicantRow): boolean => row.status === APPLICANT_STATUS.withdrawn
//#endregion

//#region Details
/** The first letter of an object key in lower case (`FirstName` -> `firstName`): the snapshot may come as stored (script 717) or as camelCase. */
const camelKey = (key: string): string => (key === '' ? key : `${key.charAt(0).toLowerCase()}${key.slice(1)}`)

/** A JSON value with every object key in camelCase. */
const camelKeys = (value: unknown): unknown => {
  if (Array.isArray(value)) return value.map(camelKeys)
  if (typeof value === 'object' && value !== null) return Object.fromEntries(Object.entries(value).map(([key, item]) => [camelKey(key), camelKeys(item)]))
  return value
}

/** The snapshot of the detail with camelCase keys (null when the API sent none, a withdrawn application). */
export const toSnapshot = (detail: ApplicantDetail): ProfileSnapshot | null => (detail.profile ? (camelKeys(detail.profile) as ProfileSnapshot) : null)

/** The applicant's name: the detail's own name, else the snapshot's. */
export const applicantNameOf = (detail: ApplicantDetail, snapshot: ProfileSnapshot | null): string =>
  emptyToUndefined(detail.applicantName) ?? joinFilled([snapshot?.firstName, snapshot?.lastName], ' ')

/** A month of the snapshot as `Mar 2024`, '' when there is none. */
const monthText = (value: string | null | undefined): string => {
  const date = isoDatePart(value)
  return date === '' ? '' : `${monthName(toPositiveInt(date.slice(5, 7)) ?? 0, 'short')} ${date.slice(0, 4)}`
}

/** A period `Mar 2020 - Present` ('' when there is no start). */
const periodText = (start: string, end: string, openEnd: string): string => (start === '' ? end : `${start} - ${end === '' ? openEnd : end}`)

/** One item of a snapshot list as the profile view shows it. */
export interface SnapshotItemView {
  key: string
  title: string
  subtitle: string
  description: string
}

/** The lists of the snapshot as the profile view shows them. */
export interface SnapshotView {
  facts: { key: string; label: string; value: string }[]
  about: string
  experiences: SnapshotItemView[]
  education: SnapshotItemView[]
  certifications: SnapshotItemView[]
  skills: string
  languages: string
  badges: string[]
}

/** The snapshot as the profile view shows it. */
export const toSnapshotView = (snapshot: ProfileSnapshot): SnapshotView => ({
  facts: [
    { key: 'Name', label: 'Name', value: joinFilled([snapshot.firstName, snapshot.lastName], ' ') },
    { key: 'Email', label: 'E-mail', value: snapshot.email ?? '' },
    { key: 'Headline', label: 'Headline', value: snapshot.headline ?? '' },
    { key: 'Diocese', label: 'Diocese', value: snapshot.dioceseName ?? '' },
    { key: 'Deanery', label: 'Deanery', value: snapshot.vicariateName ?? '' },
    { key: 'Parish', label: 'Parish', value: snapshot.parishName ?? '' },
    { key: 'Organization', label: 'Organization', value: snapshot.organizationName ?? '' },
  ],
  about: snapshot.about ?? '',
  experiences: (snapshot.experiences ?? []).map((item, index) => ({
    key: `Experience${String(index + 1)}`,
    title: joinFilled([item.title, item.organization], ' - '),
    subtitle: joinFilled([periodText(monthText(item.startMonth), monthText(item.endMonth), 'Present'), item.location], ' | '),
    description: item.description ?? '',
  })),
  education: (snapshot.education ?? []).map((item, index) => ({
    key: `Education${String(index + 1)}`,
    title: joinFilled([item.qualification, item.field, item.school], ' - '),
    subtitle: joinFilled([item.educationLevel, periodText(intToText(item.startYear), intToText(item.endYear), '')], ' | '),
    description: '',
  })),
  certifications: (snapshot.certifications ?? []).map((item, index) => ({
    key: `Certification${String(index + 1)}`,
    title: joinFilled([item.name, item.issuer], ' - '),
    subtitle: joinFilled([monthText(item.issuedMonth), item.expiresMonth ? `Expires ${monthText(item.expiresMonth)}` : '', item.link], ' | '),
    description: item.description ?? '',
  })),
  skills: (snapshot.skills ?? []).map((skill) => skill.name ?? '').filter((name) => name !== '').join(', '),
  languages: (snapshot.languages ?? []).map((language) => joinFilled([language.name, language.level ? `(${language.level})` : ''], ' ')).join(', '),
  badges: (snapshot.badges ?? []).map((badge) => badge.label ?? '').filter((label) => label !== ''),
})

/** The résumé line: its name, type and size. */
export const resumeText = (detail: ApplicantDetail): string =>
  detail.resume ? joinFilled([detail.resume.displayName, detail.resume.fileType.toUpperCase(), formatFileSize(detail.resume.sizeBytes)], ' | ') : ''

/** The answer of a question as one line of text: the value (a date shown as a date), the chosen options or the file name; `''` when not answered. */
const answerText = (answer: ApplicantAnswer): string => {
  if (answer.file) return answer.file.displayName
  if (answer.options.length > 0) return answer.options.map((option) => option.text).join(', ')
  const date = answer.kind === QUESTION_KIND_DATE ? isoDatePart(answer.value) : ''
  return date === '' ? answer.value ?? '' : formatDate(date)
}

/** The answers as the page lists them, with the screen-out mark of a chosen option. */
export const toAnswerViews = (answers: readonly ApplicantAnswer[]): ApplicantAnswerView[] =>
  answers.map((answer, index) => ({
    key: `${String(index + 1)}-${idToText(answer.questionId)}`,
    question: joinFilled([`${String(index + 1)}.`, answer.questionText], ' '),
    answer: answerText(answer),
    screenedOut: answer.options.some((option) => option.isScreenOut),
    file: answer.file,
  }))

/** The history as rows: the status, when and by whom, and the note written with it. */
export const toHistoryItems = (history: readonly ApplicantHistoryItem[]): RowListItem[] =>
  history.map((item, index) => ({
    id: String(index + 1),
    primary: joinFilled([applicantStatusName(item.status), item.note], ': '),
    secondary: joinFilled([instantText(item.at), item.byName], ' | '),
  }))

/** The notes as rows: the note, then when and by whom. */
export const toNoteItems = (notes: readonly ApplicantNote[]): RowListItem[] =>
  notes.map((note) => ({ id: idToText(note.id), primary: note.note, secondary: joinFilled([instantText(note.at), note.byName], ' | ') }))

/** The status actions the API allows now, with their button words (D5-5). */
export const statusActions = (detail: ApplicantDetail): StatusChangeTarget[] =>
  detail.allowedStatuses.flatMap((status): StatusChangeTarget[] => {
    if (status === APPLICANT_STATUS.shortlisted) return [{ newStatus: status, label: detail.status === APPLICANT_STATUS.applied ? 'Shortlist' : 'Move Back To Shortlisted' }]
    if (status === APPLICANT_STATUS.selected) return [{ newStatus: status, label: 'Select' }]
    if (status === APPLICANT_STATUS.notSelected) return [{ newStatus: status, label: 'Not Selected' }]
    return []
  })

/** The word of an interview status. */
export const interviewStatusName = (status: number): string => INTERVIEW_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of an interview status. */
export const interviewStatusTone = (status: number): 'info' | 'success' | 'warning' | 'neutral' => {
  if (status === INTERVIEW_STATUS.accepted) return 'success'
  if (status === INTERVIEW_STATUS.anotherTimeAsked) return 'warning'
  if (status === INTERVIEW_STATUS.canceled) return 'neutral'
  return 'info'
}

/** The word of an interview mode. */
const interviewModeName = (mode: number): string => INTERVIEW_MODE_OPTIONS.find((option) => option.value === idToText(mode))?.label ?? ''

/** The start of an interview in its own zone (`12/10/2026 2:00 PM Central Time`). */
const startInZoneText = (interview: Pick<ApplicantInterview, 'startsAt' | 'timeZoneId'>): string =>
  `${formatUtcInstantInZone(interview.startsAt, interview.timeZoneId)} ${timeZoneLabel(interview.timeZoneId)}`

/** An interview as the list shows it: the start in its zone and in the viewer's, the length, mode, place or link, the notes. */
export const toInterviewView = (interview: ApplicantInterview): InterviewView => ({
  id: interview.id,
  title: startInZoneText(interview),
  status: interview.status,
  facts: [
    { key: 'YourTime', label: 'Your Time', value: instantText(interview.startsAt) },
    { key: 'Length', label: 'Length', value: `${intToText(interview.durationMinutes)} minutes` },
    { key: 'Mode', label: 'Mode', value: interviewModeName(interview.mode) },
    { key: 'Place', label: interview.mode === toPositiveInt(INTERVIEW_MODE.online) ? 'Meeting Link' : 'Place', value: interview.meetingLink ?? interview.location ?? '' },
    { key: 'ProposedBy', label: 'Proposed By', value: joinFilled([interview.proposedByName, instantText(interview.proposedAt)], ' | ') },
    { key: 'Note', label: 'Note', value: interview.note ?? '' },
    { key: 'AnswerNote', label: 'Applicant Note', value: interview.answerNote ?? '' },
    { key: 'CancelNote', label: 'Cancel Note', value: interview.cancelNote ?? '' },
  ].filter((fact) => fact.value !== ''),
  canCancel: interview.canCancel,
})

/** A file name with only safe characters, else the fallback (the API sends its own attachment name; this is the name the browser saves). */
export const downloadName = (displayName: string | null | undefined, fallback: string): string => emptyToUndefined(displayName?.replace(/[\\/:*?"<>|]/g, '')) ?? fallback

/** The file name the résumé is saved as when it has none. */
export const DEFAULT_RESUME_FILE = 'resume'

/** The file name a file answer is saved as when it has none. */
export const DEFAULT_ANSWER_FILE = 'file'
//#endregion

//#region Actions
/** An empty note. */
export const EMPTY_NOTE: NoteFormValues = Object.freeze({ note: '' })

/** The body of a status change. */
export const toStatusInput = (detail: ApplicantDetail, target: StatusChangeTarget, v: NoteFormValues): ApplicantStatusInput => ({
  applicationId: detail.applicationId,
  expectedStatus: detail.status,
  newStatus: target.newStatus,
  note: emptyToUndefined(v.note) ?? null,
})

/** The body of a note. */
export const toNoteInput = (applicationId: number, v: NoteFormValues): ApplicantNoteInput => ({ applicationId, note: v.note.trim() })

/** The body of a cancel. */
export const toCancelInput = (interviewId: number, v: NoteFormValues): InterviewCancelInput => ({ interviewId, note: emptyToUndefined(v.note) ?? null })

/** The time-zone options: the seven USA zones and the browser's own zone when it is another one. */
export const timeZoneOptions = (): FieldOption[] => {
  const own = browserTimeZoneId()
  const zones = USA_TIME_ZONES.map((zone) => ({ value: zone.id, label: zone.label }))
  return zones.some((zone) => zone.value === own) ? zones : [...zones, { value: own, label: own }]
}

/** A new Propose Interview form: today, no time, the browser's zone, the default length, in person. */
export const emptyInterviewForm = (): InterviewFormValues => ({
  date: todayIsoDate(),
  time: '',
  timeZoneId: browserTimeZoneId(),
  durationMinutes: intToText(HIRING_LIMITS.durationDefault),
  mode: INTERVIEW_MODE.inPerson,
  location: '',
  meetingLink: '',
  note: '',
})

/** The date and time parts of a `yyyy-MM-dd` and `HH:mm` pair, or `undefined`. */
const wallParts = (date: string, time: string): number[] | undefined => {
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(date)
  const clock = /^(\d{2}):(\d{2})$/.exec(time)
  if (!match || !clock) return undefined
  const parts = [match[1], match[2], match[3], clock[1], clock[2]].map((part) => toNumberOrUndefined(part))
  return parts.every((part) => part !== undefined) ? (parts as number[]) : undefined
}

/** The offset of a zone at an instant in milliseconds (the zone's wall clock minus UTC), read from the browser's `Intl` data. */
const zoneOffsetMs = (instantMs: number, timeZone: string): number => {
  const formatter = new Intl.DateTimeFormat('en-US', { timeZone, hourCycle: 'h23', year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', second: '2-digit' })
  const parts: Record<string, number> = {}
  for (const part of formatter.formatToParts(instantMs)) parts[part.type] = toNumberOrUndefined(part.value) ?? 0
  const wall = Date.UTC(parts.year ?? 0, (parts.month ?? 1) - 1, parts.day ?? 1, parts.hour ?? 0, parts.minute ?? 0, parts.second ?? 0)
  return wall - Math.floor(instantMs / 1000) * 1000
}

/** The UTC milliseconds of a wall date and time in a zone (two passes, so a daylight-saving change is met), or `undefined`. */
const zonedWallTimeMs = (date: string, time: string, timeZone: string): number | undefined => {
  const parts = wallParts(date, time)
  if (!parts || !isKnownTimeZone(timeZone)) return undefined
  const [year = 0, month = 1, day = 1, hour = 0, minute = 0] = parts
  const wall = Date.UTC(year, month - 1, day, hour, minute)
  const first = wall - zoneOffsetMs(wall, timeZone)
  return wall - zoneOffsetMs(first, timeZone)
}

/** The minutes from now to the interview's start in its zone (the preview of the start rule), or `undefined`. */
export const minutesAhead = (v: InterviewFormValues): number | undefined => {
  const start = zonedWallTimeMs(v.date, v.time, v.timeZoneId)
  return start === undefined ? undefined : (start - Date.now()) / 60000
}

/** The body of Propose Interview: the start as a UTC instant (`2026-12-10T20:00:00Z`) and the place or the link by mode. */
export const toInterviewInput = (applicationId: number, v: InterviewFormValues): InterviewInput => {
  const start = zonedWallTimeMs(v.date, v.time, v.timeZoneId)
  const online = v.mode === INTERVIEW_MODE.online
  return {
    applicationId,
    startsAt: start === undefined ? '' : new Date(start).toISOString().replace(/\.\d{3}Z$/, 'Z'),
    timeZoneId: v.timeZoneId,
    durationMinutes: toPositiveInt(v.durationMinutes.trim()) ?? 0,
    mode: toPositiveInt(v.mode) ?? 0,
    location: online ? null : emptyToUndefined(v.location) ?? null,
    meetingLink: online ? emptyToUndefined(v.meetingLink) ?? null : null,
    note: emptyToUndefined(v.note) ?? null,
  }
}

//#endregion

//#region Messages
/** An empty composer. */
export const EMPTY_MESSAGE: MessageFormValues = Object.freeze({ body: '' })

/** The body of a message. */
export const toMessageInput = (applicationId: number, v: MessageFormValues): MessageInput => ({ applicationId, body: v.body.trim() })

/** The loaded pages of the thread as one list, oldest first (the API sends newest first). */
export const threadMessages = (data: InfiniteData<ApiResult<PagedResult<MessageRow>>> | undefined): MessageRow[] =>
  (data?.pages ?? []).flatMap((page) => page.data.items).slice().reverse()

/** The line over a message: who wrote it and when. */
export const messageHeading = (message: MessageRow): string => joinFilled([message.senderName, instantText(message.sentAt)], ' | ')
//#endregion
