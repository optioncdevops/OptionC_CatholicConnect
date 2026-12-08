import type { PageQuery } from '@app/api/unwrapEnvelope'

//#region List
/** The count of one status of a job's applications (the tabs of Applicants). */
export interface ApplicantStatusCount {
  status: number
  count: number
}

/** `Applicant/GetApplicantCounts` (PHASE.md JP5 D5-3): the job's title, state (1 Draft to 4 Closed) and openings, and the count per status. */
export interface ApplicantCounts {
  jobId: number
  jobTitle: string
  state: number
  openings: number
  counts: ApplicantStatusCount[]
}

/**
 * The query of `Applicant/GetApplicants` (`ApplicantQueryDTO`, D5-3): the job, one status (none = the active ones 1 to 4), the "not qualified" and "not yet viewed"
 * filters, the name search, the paging (page size up to 50) and `sortBy` "1" applied newest, "2" applied oldest, "3" name A to Z, "4" status.
 */
export interface ApplicantQuery {
  jobId: number
  status?: number
  notQualified?: boolean
  notViewed?: boolean
  search?: string
  pageNumber: number
  pageSize: number
  sortBy: string
}

/**
 * A row of Applicants (`ApplicantRowResult`, D5-3). The name and headline come from the snapshot sent with the application; `isUnderAge` is read live;
 * `appliedAt`, `nextInterviewAt` and `statusChangedAt` are UTC instants. A withdrawn row (D5-15) carries the name and the times only.
 */
export interface ApplicantRow {
  applicationId: number
  applicantName: string
  headline: string | null
  status: number
  isNotQualified: boolean
  isUnderAge: boolean
  appliedAt: string
  isViewed: boolean
  unreadMessages: number
  nextInterviewAt: string | null
  /** Assumed name (not in the contract): when the status last changed, shown as the withdrawal time of a withdrawn row. */
  statusChangedAt?: string | null
}

/** The filters of Applicants beside the table state: the status tab, Not Qualified (`''` any, `'true'`, `'false'`), Not Yet Viewed and the sort. */
export interface ApplicantFilters {
  statusTab: string
  notQualified: string
  notViewed: string
  sortBy: string
}

/** A job of the poster's unit as the job picker lists it (`Job/GetMyJobs` rows). */
export interface ApplicantJobOption {
  id: number
  title: string
  state: number
}

/** The query of the job picker: a title search over the unit's jobs. */
export type ApplicantJobQuery = PageQuery
//#endregion

//#region Details
/** A file of an application (the résumé copy): its id, the name it was sent with, its type (extension) and size. */
export interface ApplicantFile {
  fileId: number
  displayName: string
  fileType: string
  sizeBytes: number
}

/** The file of a File answer. */
export interface ApplicantAnswerFile {
  fileId: number
  displayName: string
}

/** A chosen option of an answer, with the screen-out mark the poster set on it. */
export interface ApplicantAnswerOption {
  text: string
  isScreenOut: boolean
}

/** One answer of the application (`kind` 1 Short Text ... 9 Link, as JP1b). */
export interface ApplicantAnswer {
  questionId: number
  questionText: string
  kind: number
  value: string | null
  options: ApplicantAnswerOption[]
  file: ApplicantAnswerFile | null
}

/** A status change (`at` a UTC instant; `byName` the poster, or the seeker for Applied and Withdrawn; `note` the private note written with it). */
export interface ApplicantHistoryItem {
  status: number
  at: string
  byName: string | null
  note: string | null
}

/** A private note of the unit (D5-7). */
export interface ApplicantNote {
  id: number
  note: string
  byName: string
  at: string
}

/**
 * An interview of the application (D5-9): `status` 1 Proposed, 2 Accepted, 3 Another Time Asked, 4 Canceled; `mode` 1 In Person, 2 Online, 3 Phone;
 * `startsAt` a UTC instant shown in `timeZoneId` and in the viewer's own zone.
 */
export interface ApplicantInterview {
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
  /** The poster's note when the interview was canceled, or null. */
  cancelNote: string | null
  /** When it was proposed (a UTC instant). */
  proposedAt: string
  /** The poster who proposed it. */
  proposedByName: string | null
  /** The API allows Cancel (Proposed or Accepted, start in the future). */
  canCancel: boolean
}

/** One experience of the snapshot (`startMonth`, `endMonth` as `yyyy-MM-dd`). */
export interface SnapshotExperience {
  title: string | null
  organization: string | null
  location: string | null
  startMonth: string | null
  endMonth: string | null
  description: string | null
}

/** One education row of the snapshot. */
export interface SnapshotEducation {
  school: string | null
  qualification: string | null
  field: string | null
  educationLevel: string | null
  startYear: number | null
  endYear: number | null
}

/** One certification of the snapshot. */
export interface SnapshotCertification {
  name: string | null
  issuer: string | null
  issuedMonth: string | null
  expiresMonth: string | null
  link: string | null
  description: string | null
}

/** One language of the snapshot. */
export interface SnapshotLanguage {
  name: string | null
  level: string | null
}

/** One badge the seeker chose to show. */
export interface SnapshotBadge {
  kind: number | null
  label: string | null
}

/** A skill of the snapshot (`{ name }`, the `FOR JSON PATH` shape). */
export interface SnapshotSkill {
  name: string | null
}

/** The profile as it was sent with the application (JP-D13, script 711 / 717), with the e-mail (D4-13). */
export interface ProfileSnapshot {
  firstName: string | null
  lastName: string | null
  email: string | null
  dioceseName: string | null
  vicariateName: string | null
  parishName: string | null
  organizationName: string | null
  headline: string | null
  about: string | null
  experiences: SnapshotExperience[] | null
  education: SnapshotEducation[] | null
  certifications: SnapshotCertification[] | null
  skills: SnapshotSkill[] | null
  languages: SnapshotLanguage[] | null
  badges: SnapshotBadge[] | null
}

/**
 * One applicant (`ApplicantResult`, D5-4). A withdrawn application (D5-15) has no profile, cover letter, résumé or answers. `allowedStatuses` are the
 * statuses the poster may move it to now (D5-5).
 */
export interface ApplicantDetail {
  applicationId: number
  jobId: number
  jobTitle: string
  /** The applicant's name as sent, also for a withdrawn application whose profile is not sent. */
  applicantName: string
  status: number
  isNotQualified: boolean
  isUnderAge: boolean
  appliedAt: string
  firstViewedAt: string | null
  /** When the seeker withdrew (a UTC instant), or null. */
  withdrawnAt: string | null
  profile: ProfileSnapshot | null
  coverLetter: string | null
  resume: ApplicantFile | null
  answers: ApplicantAnswer[]
  history: ApplicantHistoryItem[]
  notes: ApplicantNote[]
  interviews: ApplicantInterview[]
  allowedStatuses: number[]
  /** The applicant's messages the unit has not read. */
  unreadMessages: number
  /** The API allows writing in the thread (not withdrawn). */
  canMessage: boolean
  /** The API allows proposing an interview (Shortlisted and none waiting for an answer). */
  canProposeInterview: boolean
}

/** An answer as the page lists it. */
export interface ApplicantAnswerView {
  key: string
  question: string
  answer: string
  screenedOut: boolean
  file: ApplicantAnswerFile | null
}

/** An interview as the list shows it. */
export interface InterviewView {
  id: number
  title: string
  status: number
  facts: { key: string; label: string; value: string }[]
  canCancel: boolean
}
//#endregion

//#region Actions
/** `ApplicantStatusDTO`: the change, with the status the poster saw (D5-6) and an optional private note. */
export interface ApplicantStatusInput {
  applicationId: number
  expectedStatus: number
  newStatus: number
  note: string | null
}

/** `ApplicantNoteDTO`. */
export interface ApplicantNoteInput {
  applicationId: number
  note: string
}

/** `InterviewDTO` (D5-9): `startsAt` a UTC instant, `timeZoneId` an IANA id. */
export interface InterviewInput {
  applicationId: number
  startsAt: string
  timeZoneId: string
  durationMinutes: number
  mode: number
  location: string | null
  meetingLink: string | null
  note: string | null
}

/** `InterviewCancelDTO`. */
export interface InterviewCancelInput {
  interviewId: number
  note: string | null
}

/** The `{ id }` answer of an insert (201). */
export interface NewIdAnswer {
  id: number
}

/** The form of a status change or a note: the note text. */
export interface NoteFormValues {
  note: string
}

/** The Propose Interview form: the date (`yyyy-MM-dd`), the time (`HH:mm`), the zone and the rest as text. */
export interface InterviewFormValues {
  date: string
  time: string
  timeZoneId: string
  durationMinutes: string
  mode: string
  location: string
  meetingLink: string
  note: string
}

/** The status change the poster asked for (opens the dialog). */
export interface StatusChangeTarget {
  newStatus: number
  label: string
}
//#endregion

//#region Messages
/** `MessageQueryDTO`: one application's thread, newest first. */
export interface MessageQuery {
  applicationId: number
  pageNumber: number
  pageSize: number
}

/** A message of the thread (`MessageResult`, D5-8): `side` 1 employer, 2 applicant; `sentAt` a UTC instant. */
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
//#endregion
