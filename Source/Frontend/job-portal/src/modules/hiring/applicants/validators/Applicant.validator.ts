import { z } from 'zod'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { InterviewFormValues, MessageFormValues, NoteFormValues } from '../types/Applicant.types'

/**
 * The limits of hiring (PHASE.md JP5 D5-16, `HiringLimits` of the API and the columns of script 718); the API validator and the procedures are authoritative.
 * Notes 1,000, messages 2,000, interview start 60 minutes to 180 days ahead, length 15 to 480 minutes, place 300, link 500, interview note 1,000, page size 50,
 * search 100.
 */
export const HIRING_LIMITS = Object.freeze({
  note: 1000,
  message: 2000,
  search: 100,
  pageSizeMax: 50,
  messagePageSize: 20,
  jobPickerSize: 20,
  interviewMinMinutesAhead: 60,
  interviewMaxDaysAhead: 180,
  durationMin: 15,
  durationMax: 480,
  durationDefault: 60,
  location: 300,
  meetingLink: 500,
  interviewNote: 1000,
} as const)

/** The statuses of an application (`ApplicationStatus`, JP4 D4-12). */
export const APPLICANT_STATUS = Object.freeze({ applied: 1, shortlisted: 2, selected: 3, notSelected: 4, withdrawn: 5 } as const)

/** The status names. */
export const APPLICANT_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Applied' },
  { value: '2', label: 'Shortlisted' },
  { value: '3', label: 'Selected' },
  { value: '4', label: 'Not Selected' },
  { value: '5', label: 'Withdrawn' },
] as const)

/** The tab of the active applications (statuses 1 to 4, the list's default: no status is sent). */
export const ACTIVE_TAB = 'active'

/** The sort of Applicants (`sortBy` "1" to "4", D5-3). */
export const APPLICANT_SORT_OPTIONS = Object.freeze([
  { value: '1', label: 'Newest First' },
  { value: '2', label: 'Oldest First' },
  { value: '3', label: 'Name A To Z' },
  { value: '4', label: 'Status' },
] as const)

/** The default sort: applied, newest first. */
export const DEFAULT_APPLICANT_SORT = '1'

/** The Not Qualified filter (`notQualified`). */
export const QUALIFIED_FILTER_OPTIONS = Object.freeze([
  { value: 'true', label: 'Not Qualified' },
  { value: 'false', label: 'Qualified' },
] as const)

/** The Not Yet Viewed filter (`notViewed` true). */
export const VIEWED_FILTER_OPTIONS = Object.freeze([{ value: 'true', label: 'Not Yet Viewed' }] as const)

/** The interview statuses (D5-9). */
export const INTERVIEW_STATUS = Object.freeze({ proposed: 1, accepted: 2, anotherTimeAsked: 3, canceled: 4 } as const)

/** The interview status names (US spelling, F-31). */
export const INTERVIEW_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Proposed' },
  { value: '2', label: 'Accepted' },
  { value: '3', label: 'Another Time Asked' },
  { value: '4', label: 'Canceled' },
] as const)

/** How an interview is held (`mode`). */
export const INTERVIEW_MODE = Object.freeze({ inPerson: '1', online: '2', phone: '3' } as const)

/** The interview modes. */
export const INTERVIEW_MODE_OPTIONS = Object.freeze([
  { value: '1', label: 'In Person' },
  { value: '2', label: 'Online' },
  { value: '3', label: 'Phone' },
] as const)

/** The Date kind of a question (JP1b `QuestionKind` 7): its answer is shown as a date. */
export const QUESTION_KIND_DATE = 7

/** Who wrote a message (`side`). */
export const MESSAGE_SIDE = Object.freeze({ employer: 1, applicant: 2 } as const)

/** The texts of the forms: the server's texts where it has one (sentence case, backend rule 0.27); the server decides. */
export const HIRING_MESSAGES = Object.freeze({
  noteRequired: 'Note is required.',
  noteTooLong: `Note must be at most ${String(HIRING_LIMITS.note)} characters.`,
  messageRequired: 'Message is required.',
  messageTooLong: `Message must be at most ${String(HIRING_LIMITS.message)} characters.`,
  textInvalid: 'The text holds characters that are not allowed.',
  dateRequired: 'Date is required.',
  timeRequired: 'Time is required.',
  timeZoneRequired: 'Time zone is required.',
  startsAtRange: `The interview must start at least ${String(HIRING_LIMITS.interviewMinMinutesAhead)} minutes and at most ${String(HIRING_LIMITS.interviewMaxDaysAhead)} days from now.`,
  durationInvalid: `Length must be a whole number of minutes from ${String(HIRING_LIMITS.durationMin)} to ${String(HIRING_LIMITS.durationMax)}.`,
  modeRequired: 'Mode is required.',
  locationRequired: 'Place is required for an interview in person or by phone.',
  locationTooLong: `Place must be at most ${String(HIRING_LIMITS.location)} characters.`,
  meetingLinkInvalid: `Meeting link must be an https address of at most ${String(HIRING_LIMITS.meetingLink)} characters.`,
  interviewNoteTooLong: `Note must be at most ${String(HIRING_LIMITS.interviewNote)} characters.`,
} as const)

/** Body texts of the pages that state a rule (sentence case). */
export const HIRING_HINTS = Object.freeze({
  notePrivate: 'Notes are private to your hiring team; the applicant never sees them.',
  withdrawn: 'The applicant withdrew this application. Only the name, the dates, the history and your notes are kept for you.',
  underAge: 'This applicant is under 18. Every message stays on Job Portal and is visible to your whole hiring team.',
  messagesClosed: 'Messages are closed for this application.',
  messagesPlain: 'Messages are sent as plain text.',
  noMessages: 'No messages yet.',
  noJob: 'Choose a job to see its applicants.',
  proposeOnlyShortlisted: 'An interview can be proposed to a shortlisted applicant.',
  cancelInterview: 'The applicant will be told that this interview is canceled.',
} as const)

/** An `https` address with a host and no space or control character (the `717` link rule). */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#][^\s]*$/i

/** The character codes of tab, line feed and carriage return: the only control characters the API takes in a text. */
const ALLOWED_CONTROL_CODES: ReadonlySet<number> = new Set([9, 10, 13])

/** True when the text holds a control character other than tab, line feed and carriage return (refused by the API). */
const hasControlCharacter = (text: string): boolean =>
  Array.from(text).some((character) => {
    const code = character.codePointAt(0) ?? 0
    return (code < 32 || code === 127) && !ALLOWED_CONTROL_CODES.has(code)
  })

/** The schema of a required note (Add Note). */
export const noteSchema = z.object({
  note: z.string().trim().min(1, HIRING_MESSAGES.noteRequired).max(HIRING_LIMITS.note, HIRING_MESSAGES.noteTooLong).refine((text) => !hasControlCharacter(text), HIRING_MESSAGES.textInvalid),
}) satisfies z.ZodType<NoteFormValues>

/** The schema of the optional note of a status change or a cancel. */
export const optionalNoteSchema = z.object({
  note: z.string().trim().max(HIRING_LIMITS.note, HIRING_MESSAGES.noteTooLong).refine((text) => !hasControlCharacter(text), HIRING_MESSAGES.textInvalid),
}) satisfies z.ZodType<NoteFormValues>

/** The schema of the message composer. */
export const messageSchema = z.object({
  body: z.string().trim().min(1, HIRING_MESSAGES.messageRequired).max(HIRING_LIMITS.message, HIRING_MESSAGES.messageTooLong).refine((text) => !hasControlCharacter(text), HIRING_MESSAGES.textInvalid),
}) satisfies z.ZodType<MessageFormValues>

/** A whole number of minutes (`60`). */
const WHOLE_NUMBER = /^\d{1,4}$/

/**
 * The schema of Propose Interview. `minutesAhead` turns the date, time and zone into the minutes from now (undefined when they do not make an instant), so
 * the start rule (60 minutes to 180 days ahead) is checked as a preview; the server checks it again.
 */
export const interviewSchema = (minutesAhead: (values: InterviewFormValues) => number | undefined): z.ZodType<InterviewFormValues, InterviewFormValues> =>
  z
    .object({
      date: z.string().min(1, HIRING_MESSAGES.dateRequired),
      time: z.string().min(1, HIRING_MESSAGES.timeRequired),
      timeZoneId: z.string().min(1, HIRING_MESSAGES.timeZoneRequired),
      durationMinutes: z.string(),
      mode: z.string().min(1, HIRING_MESSAGES.modeRequired),
      location: z.string(),
      meetingLink: z.string(),
      note: z.string().max(HIRING_LIMITS.interviewNote, HIRING_MESSAGES.interviewNoteTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.date !== '' && v.time !== '' && v.timeZoneId !== '') {
        const ahead = minutesAhead(v)
        if (ahead === undefined || ahead < HIRING_LIMITS.interviewMinMinutesAhead || ahead > HIRING_LIMITS.interviewMaxDaysAhead * 24 * 60) {
          ctx.addIssue({ code: 'custom', path: ['time'], message: HIRING_MESSAGES.startsAtRange })
        }
      }
      const duration = v.durationMinutes.trim()
      const minutes = WHOLE_NUMBER.test(duration) ? toNumberOrUndefined(duration) : undefined
      if (minutes === undefined || minutes < HIRING_LIMITS.durationMin || minutes > HIRING_LIMITS.durationMax) ctx.addIssue({ code: 'custom', path: ['durationMinutes'], message: HIRING_MESSAGES.durationInvalid })
      const location = v.location.trim()
      if (v.mode === INTERVIEW_MODE.inPerson || v.mode === INTERVIEW_MODE.phone) {
        if (location === '') ctx.addIssue({ code: 'custom', path: ['location'], message: HIRING_MESSAGES.locationRequired })
        else if (location.length > HIRING_LIMITS.location) ctx.addIssue({ code: 'custom', path: ['location'], message: HIRING_MESSAGES.locationTooLong })
      }
      if (v.mode === INTERVIEW_MODE.online) {
        const link = v.meetingLink.trim()
        if (link === '' || link.length > HIRING_LIMITS.meetingLink || !HTTPS_ADDRESS.test(link)) ctx.addIssue({ code: 'custom', path: ['meetingLink'], message: HIRING_MESSAGES.meetingLinkInvalid })
      }
    })
