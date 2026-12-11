/** An option of a question of the apply form: its id and text (screen-out flags are never sent to the seeker). */
export interface ApplyQuestionOption {
  id: number
  text: string
}

/**
 * A question of the job's application form (`GetApplyForm`), in order. `kind`: 1 Short Text, 2 Long Text, 3 Yes / No, 4 Single Choice, 5 Multiple Choice,
 * 6 Number, 7 Date, 8 File, 9 Link; only 3, 4 and 5 have options.
 */
export interface ApplyQuestion {
  id: number
  kind: number
  text: string
  helpText: string | null
  isRequired: boolean
  options: ApplyQuestionOption[]
}

/** A résumé of the seeker's library (the JP3 list): `fileType` is the extension, `uploadedAt` a UTC instant. */
export interface ApplyResume {
  id: number
  name: string
  fileType: string
  sizeBytes: number
  isDefault: boolean
  uploadedAt: string
}

/** How complete the seeker's profile is: the percent and the codes of what is missing. */
export interface ApplyCompleteness {
  percent: number
  missing: string[]
}

/**
 * The apply form of a job (`Application/GetApplyForm`, PHASE.md D4-8): the job's title and hiring unit, the résumé and cover-letter modes (1 Required,
 * 2 Optional, 3 Hidden), the questions, the seeker's résumés, the profile completeness and whether the seeker already applied.
 */
export interface ApplyForm {
  jobId: number
  jobTitle: string
  hiringName: string
  resumeMode: number
  coverLetterMode: number
  questions: ApplyQuestion[]
  resumes: ApplyResume[]
  completeness: ApplyCompleteness
}

/** One answer of the `answers` JSON part: the text of a text, number, date or link question, or the chosen option ids of a choice question. */
export interface ApplyAnswerInput {
  questionId: number
  value: string | null
  optionIds: number[]
}

/** The file answer of a File question (sent as `answerFiles` with its id in `answerFileQuestionIds`, in the same order). */
export interface ApplyFileAnswer {
  questionId: number
  file: File
}

/** What `Application/Apply` sends as multipart: a library résumé id or an uploaded file (or neither), the cover letter, the answers and the file answers. */
export interface ApplyInput {
  jobId: number
  resumeId: number | null
  resumeFile: File | null
  coverLetter: string | null
  answers: ApplyAnswerInput[]
  files: ApplyFileAnswer[]
}

/** The answer of `Application/Apply` (201): the id of the new application. */
export interface ApplyAnswer {
  id: number
}

/** The answer of one question in the form: every kind keeps its value in one of the four fields. */
export interface AnswerFormValues {
  /** Short Text, Long Text, Number, Date (`yyyy-MM-dd`), Link. */
  text: string
  /** Yes / No and Single Choice: the chosen option id as text. */
  choice: string
  /** Multiple Choice: the chosen option ids as text. */
  optionIds: string[]
  /** File: the chosen file (one). */
  files: File[]
}

/** The values of the Apply form; `answers` is keyed by `q{questionId}`. `resumeSource`: `library`, `upload` or `none`. */
export interface ApplyFormValues {
  resumeSource: string
  resumeId: string
  resumeFiles: File[]
  coverLetter: string
  answers: Record<string, AnswerFormValues>
}

/**
 * A row of My Applications (PHASE.md D4-10). `kind` 1 an application in Job Portal (`applicationId`, `status` 1 Applied to 5 Withdrawn, `viewedByEmployer`),
 * kind 2 a job on the employer's website marked "I applied" (no application id or status). `appliedAt` is a UTC instant.
 */
export interface MyApplicationRow {
  kind: number
  applicationId: number | null
  jobId: number
  jobTitle: string
  hiringName: string
  status: number | null
  appliedAt: string
  viewedByEmployer: boolean
  /** JP5: the employer's messages the seeker has not read. */
  unreadMessages: number
  /** JP5: an interview proposal waits for the seeker's answer. */
  hasProposedInterview: boolean
}

/** The query of `Application/GetMyApplications`: an optional status and the paging. */
export interface MyApplicationsQuery {
  status?: number
  pageNumber: number
  pageSize: number
}

/** A status change of an application (`at` a UTC instant). */
export interface ApplicationHistoryItem {
  status: number
  at: string
}

/** An answer as the application detail shows it: the question, its kind, the value, the chosen option texts and the file name. */
export interface ApplicationAnswerView {
  questionText: string
  kind: number
  value: string | null
  options: string[]
  fileName: string | null
}

/** One application of the seeker (`Application/GetMyApplication`): readable after the job closed. */
export interface MyApplicationDetail {
  id: number
  jobId: number
  jobTitle: string
  hiringName: string
  status: number
  viewedByEmployer: boolean
  appliedAt: string
  history: ApplicationHistoryItem[]
  coverLetter: string | null
  resumeName: string | null
  answers: ApplicationAnswerView[]
  canWithdraw: boolean
  /** JP5: the interviews proposed by the employer, oldest first (by the time proposed, as `usp_Application_Manage` 4 orders them). */
  interviews: SeekerInterview[]
  /** JP5: the employer's messages the seeker has not read. */
  unreadMessages: number
  /** JP5: the seeker may write (the application is not withdrawn). */
  canMessage: boolean
}

/**
 * An interview proposed to the seeker (PHASE.md JP5 D5-9): `status` 1 Proposed, 2 Accepted, 3 Another Time Asked, 4 Canceled; `mode` 1 In Person, 2 Online,
 * 3 Phone; `startsAt` a UTC instant shown in `timeZoneId` and in the seeker's own zone; `canAnswer` while it is Proposed and has not started.
 */
export interface SeekerInterview {
  id: number
  status: number
  startsAt: string
  timeZoneId: string
  durationMinutes: number
  mode: number
  location: string | null
  meetingLink: string | null
  note: string | null
  answerNote: string | null
  /** The employer's note when it canceled the interview, or null. */
  cancelNote: string | null
  canAnswer: boolean
}

/** An interview as the list shows it. */
export interface SeekerInterviewView {
  id: number
  title: string
  status: number
  facts: { key: string; label: string; value: string }[]
  canAnswer: boolean
}

/** `InterviewAnswerDTO`: Ask For Another Time with the times that suit the seeker. */
export interface InterviewAnswerInput {
  interviewId: number
  note: string
}

/** The Ask For Another Time form. */
export interface AnotherTimeFormValues {
  note: string
}

/** `MessageQueryDTO`: one application's thread, newest first. */
export interface MessageQuery {
  applicationId: number
  pageNumber: number
  pageSize: number
}

/** A message of the thread (`MessageResult`, D5-8): `side` 1 employer (the sender's name is the hiring name), 2 the seeker; `sentAt` a UTC instant. */
export interface MessageRow {
  id: number
  side: number
  senderName: string
  body: string
  sentAt: string
  /** The other side has opened the thread since it was written: shown as Read on the reader's own messages. */
  isRead: boolean
  /** An incoming message that was unread until this read of the thread (script 726; always false for the reader's own side): shown as New. */
  isNew: boolean
}

/** `MessageDTO`. */
export interface MessageInput {
  applicationId: number
  body: string
}

/** The composer form. */
export interface MessageFormValues {
  body: string
}

/** The `{ id }` answer of an insert (201). */
export interface NewIdAnswer {
  id: number
}

/** The filter of My Applications beside the table state (`''` = every status). */
export interface MyApplicationFilters {
  status: string
}

/** An answer as the detail page lists it. */
export interface AnswerView {
  key: string
  question: string
  answer: string
}
