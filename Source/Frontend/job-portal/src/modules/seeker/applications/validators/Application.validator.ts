import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'
import type { AnotherTimeFormValues, ApplyForm, ApplyFormValues, MessageFormValues } from '../types/Application.types'

/** The limits of Easy Apply (PHASE.md JP4 D4-8, the `JobPortal.Application` and `ApplicationAnswer` columns); the API validator and the procedure are authoritative. */
export const APPLY_LIMITS = Object.freeze({ coverLetter: 4000, shortText: 300, longText: 4000, link: 500, pageSizeMax: 50 } as const)

/** The file rule of the API for the résumé and the file answers (JP-D21, checked again by content on the server): a PDF, DOC or DOCX of at most 5 MB. */
export const APPLY_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['pdf', 'doc', 'docx'] } as const)

/** The modes of the résumé and the cover letter. */
export const FIELD_MODE = Object.freeze({ required: 1, optional: 2, hidden: 3 } as const)

/** The kinds of a question (as the API sends them). */
export const ANSWER_KIND = Object.freeze({
  shortText: 1, longText: 2, yesNo: 3, singleChoice: 4, multipleChoice: 5, number: 6, date: 7, file: 8, link: 9,
} as const)

/** Where the résumé of an application comes from. */
export const RESUME_SOURCE = Object.freeze({ library: 'library', upload: 'upload', none: 'none' } as const)

/** The kinds of a My Applications row. */
export const APPLICATION_KIND = Object.freeze({ jobPortal: 1, website: 2 } as const)

/** The statuses of an application (`ApplicationStatus`, D4-12): the My Applications filter and the badges. */
export const APPLICATION_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Applied' },
  { value: '2', label: 'Shortlisted' },
  { value: '3', label: 'Selected' },
  { value: '4', label: 'Not Selected' },
  { value: '5', label: 'Withdrawn' },
] as const)

/** The texts of the Apply form: the server's texts where it has one (sentence case, backend rule 0.27); the server decides. */
export const APPLY_MESSAGES = Object.freeze({
  resumeRequired: 'Choose a résumé from your library or upload one.',
  resumeFileRequired: 'Choose a file to upload.',
  fileInvalid: `The file must be a PDF, DOC or DOCX file of at most ${String(APPLY_FILE_LIMITS.maxSizeMb)} MB.`,
  coverLetterRequired: 'Cover letter is required.',
  coverLetterTooLong: `Cover letter must be at most ${String(APPLY_LIMITS.coverLetter)} characters.`,
  answerRequired: 'This question is required.',
  shortTextTooLong: `Enter at most ${String(APPLY_LIMITS.shortText)} characters.`,
  longTextTooLong: `Enter at most ${String(APPLY_LIMITS.longText)} characters.`,
  numberInvalid: 'Enter a number.',
  dateInvalid: 'Enter a valid date.',
  linkInvalid: `Enter an https address of at most ${String(APPLY_LIMITS.link)} characters.`,
} as const)

/** The help texts of the Apply form that state a limit (body text, sentence case). */
export const APPLY_HINTS = Object.freeze({
  file: `A PDF, DOC or DOCX file of at most ${String(APPLY_FILE_LIMITS.maxSizeMb)} MB.`,
  upload: 'The file is sent with this application only; it is not added to My Résumés.',
  completeness: 'The employer sees your profile as it is when you apply.',
  withdraw: 'The employer will see that you withdrew. You cannot apply to this job again.',
} as const)

/** A decimal number (`12`, `-3.5`). */
const NUMBER = /^-?\d+(\.\d+)?$/

/** A date as the date picker keeps it. */
const ISO_DATE = /^\d{4}-\d{2}-\d{2}$/

/** An `https` address without spaces. */
const HTTPS_ADDRESS = /^https:\/\/[^\s/$.?#][^\s]*$/i

/** The extension of a file name in lower case. */
const extensionOf = (name: string): string => name.split('.').pop()?.toLowerCase() ?? ''

/** The problem of a chosen file (type and size, a preview only: the server checks the bytes), or `undefined` when it may be sent. */
export const validateApplyFile = (file: File): string | undefined => {
  if (!(APPLY_FILE_LIMITS.extensions as readonly string[]).includes(extensionOf(file.name))) return APPLY_MESSAGES.fileInvalid
  if (file.size === 0 || file.size > megabytesToBytes(APPLY_FILE_LIMITS.maxSizeMb)) return APPLY_MESSAGES.fileInvalid
  return undefined
}

/** The key of a question's answer in the form (`q12`). */
export const answerKey = (questionId: number): string => `q${String(questionId)}`

const answerSchema = z.object({ text: z.string(), choice: z.string(), optionIds: z.array(z.string()), files: z.array(z.instanceof(File)) })

/** The problem of a text answer of a kind once something was typed, or `undefined`. */
const textProblem = (kind: number, text: string): string | undefined => {
  if (kind === ANSWER_KIND.shortText && text.length > APPLY_LIMITS.shortText) return APPLY_MESSAGES.shortTextTooLong
  if (kind === ANSWER_KIND.longText && text.length > APPLY_LIMITS.longText) return APPLY_MESSAGES.longTextTooLong
  if (kind === ANSWER_KIND.number && !NUMBER.test(text)) return APPLY_MESSAGES.numberInvalid
  if (kind === ANSWER_KIND.date && !ISO_DATE.test(text)) return APPLY_MESSAGES.dateInvalid
  if (kind === ANSWER_KIND.link && !(text.length <= APPLY_LIMITS.link && HTTPS_ADDRESS.test(text))) return APPLY_MESSAGES.linkInvalid
  return undefined
}

/**
 * The schema of the Apply form, built from the job's apply form: the résumé and the cover letter by their modes and each question by its kind (required,
 * length, number, date, https link, the options of the question, one file). A preview only: the server checks everything again by question and option id.
 */
export const applySchema = (form: ApplyForm): z.ZodType<ApplyFormValues, ApplyFormValues> =>
  z
    .object({
      resumeSource: z.string(),
      resumeId: z.string(),
      resumeFiles: z.array(z.instanceof(File)),
      coverLetter: z.string(),
      answers: z.record(z.string(), answerSchema),
    })
    .superRefine((v, ctx) => {
      if (form.resumeMode !== FIELD_MODE.hidden) {
        if (v.resumeSource === RESUME_SOURCE.library && v.resumeId === '') ctx.addIssue({ code: 'custom', path: ['resumeId'], message: APPLY_MESSAGES.resumeRequired })
        if (v.resumeSource === RESUME_SOURCE.upload) {
          const [file] = v.resumeFiles
          const problem = file ? validateApplyFile(file) : APPLY_MESSAGES.resumeFileRequired
          if (problem) ctx.addIssue({ code: 'custom', path: ['resumeFiles'], message: problem })
        }
        if (form.resumeMode === FIELD_MODE.required && v.resumeSource === RESUME_SOURCE.none) ctx.addIssue({ code: 'custom', path: ['resumeSource'], message: APPLY_MESSAGES.resumeRequired })
      }
      if (form.coverLetterMode !== FIELD_MODE.hidden) {
        const letter = v.coverLetter.trim()
        if (form.coverLetterMode === FIELD_MODE.required && letter === '') ctx.addIssue({ code: 'custom', path: ['coverLetter'], message: APPLY_MESSAGES.coverLetterRequired })
        else if (letter.length > APPLY_LIMITS.coverLetter) ctx.addIssue({ code: 'custom', path: ['coverLetter'], message: APPLY_MESSAGES.coverLetterTooLong })
      }
      for (const question of form.questions) {
        const key = answerKey(question.id)
        const answer = v.answers[key] ?? { text: '', choice: '', optionIds: [], files: [] }
        const optionIds = new Set(question.options.map((option) => String(option.id)))
        if (question.kind === ANSWER_KIND.yesNo || question.kind === ANSWER_KIND.singleChoice) {
          if (answer.choice === '' ? question.isRequired : !optionIds.has(answer.choice)) ctx.addIssue({ code: 'custom', path: ['answers', key, 'choice'], message: APPLY_MESSAGES.answerRequired })
        } else if (question.kind === ANSWER_KIND.multipleChoice) {
          const invalid = answer.optionIds.some((id) => !optionIds.has(id))
          if ((answer.optionIds.length === 0 && question.isRequired) || invalid) ctx.addIssue({ code: 'custom', path: ['answers', key, 'optionIds'], message: APPLY_MESSAGES.answerRequired })
        } else if (question.kind === ANSWER_KIND.file) {
          const [file] = answer.files
          const problem = file ? validateApplyFile(file) : question.isRequired ? APPLY_MESSAGES.answerRequired : undefined
          if (problem) ctx.addIssue({ code: 'custom', path: ['answers', key, 'files'], message: problem })
        } else {
          const text = answer.text.trim()
          const problem = text === '' ? (question.isRequired ? APPLY_MESSAGES.answerRequired : undefined) : textProblem(question.kind, text)
          if (problem) ctx.addIssue({ code: 'custom', path: ['answers', key, 'text'], message: problem })
        }
      }
    })

//#region Messages and interviews (JP5)
/** The limits of the thread and of an answer to an interview (PHASE.md JP5 D5-8, D5-9, `HiringLimits` of the API); the API is authoritative. */
export const HIRING_LIMITS = Object.freeze({ message: 2000, answerNote: 500, messagePageSize: 20 } as const)

/** Who wrote a message (`side`). */
export const MESSAGE_SIDE = Object.freeze({ employer: 1, applicant: 2 } as const)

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
export const INTERVIEW_MODE_OPTIONS = Object.freeze([
  { value: '1', label: 'In Person' },
  { value: '2', label: 'Online' },
  { value: '3', label: 'Phone' },
] as const)

/** The online mode (its place is a meeting link). */
export const INTERVIEW_MODE_ONLINE = 2

/** The texts of the forms: the server's texts where it has one (sentence case, backend rule 0.27); the server decides. */
export const HIRING_MESSAGES = Object.freeze({
  messageRequired: 'Message is required.',
  messageTooLong: `Message must be at most ${String(HIRING_LIMITS.message)} characters.`,
  textInvalid: 'The text holds characters that are not allowed.',
  answerNoteRequired: 'Note is required.',
  answerNoteTooLong: `Note must be at most ${String(HIRING_LIMITS.answerNote)} characters.`,
} as const)

/** Body texts of the page (sentence case). */
export const HIRING_HINTS = Object.freeze({
  messagesClosed: 'Messages are closed for this application.',
  messagesPlain: 'Messages are sent as plain text.',
  noMessages: 'No messages yet.',
  noInterviews: 'The interviews the employer proposes show here.',
  accept: 'The employer will be told that you accept this interview.',
  anotherTime: 'Tell the employer which days and times suit you.',
} as const)

/** The character codes of tab, line feed and carriage return: the only control characters the API takes in a text. */
const ALLOWED_CONTROL_CODES: ReadonlySet<number> = new Set([9, 10, 13])

/** True when the text holds a control character other than tab, line feed and carriage return (refused by the API). */
const hasControlCharacter = (text: string): boolean =>
  Array.from(text).some((character) => {
    const code = character.codePointAt(0) ?? 0
    return (code < 32 || code === 127) && !ALLOWED_CONTROL_CODES.has(code)
  })

/** The schema of the message composer. */
export const messageSchema = z.object({
  body: z.string().trim().min(1, HIRING_MESSAGES.messageRequired).max(HIRING_LIMITS.message, HIRING_MESSAGES.messageTooLong).refine((text) => !hasControlCharacter(text), HIRING_MESSAGES.textInvalid),
}) satisfies z.ZodType<MessageFormValues>

/** The schema of Ask For Another Time (a note of 1 to 500 characters). */
export const anotherTimeSchema = z.object({
  note: z.string().trim().min(1, HIRING_MESSAGES.answerNoteRequired).max(HIRING_LIMITS.answerNote, HIRING_MESSAGES.answerNoteTooLong).refine((text) => !hasControlCharacter(text), HIRING_MESSAGES.textInvalid),
}) satisfies z.ZodType<AnotherTimeFormValues>
//#endregion
