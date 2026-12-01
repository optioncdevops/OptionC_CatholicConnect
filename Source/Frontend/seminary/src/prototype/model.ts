/**
 * The records of the prototype's in-memory Seminary API: the shapes the real API will answer with. The modules re-export the ones they use from their
 * own `types/` file, so a page never imports from here directly.
 */

//#region Shared Terms
export type SeminaryType = 'Minor Seminary' | 'Major Seminary' | 'Religious Seminary'
export type OwnerType = 'Diocese' | 'Congregation'
export type FormationStage = 'Propaedeutic' | 'Discipleship' | 'Configuration' | 'Vocational Synthesis' | 'Minor Seminary Pathway'
export type SponsorType = 'Diocesan' | 'Religious'
export type StaffRole = 'Admin' | 'Formator' | 'Faculty'
export type PermissionGroup = 'Administration' | 'Formation Decisions'
export type SeminarianStatus = 'Active' | 'On Leave' | 'Withdrawn' | 'Dismissed' | 'Ordained/Closed' | 'Transitioned'
export type FormationPath = 'Minor Seminary' | 'College' | 'Pre-Theology' | 'Theology'
export type EvaluationState = 'Not Opened' | 'Draft' | 'Faculty Review' | 'Sent Back' | 'Admin Signed' | 'Seminarian Read' | 'Released' | 'Acknowledged'

/** The four stages of the Program of Priestly Formation (6th edition), in order. */
export const PPF_STAGES: readonly FormationStage[] = ['Propaedeutic', 'Discipleship', 'Configuration', 'Vocational Synthesis']

/** The menus of the staff side, in the order of the sidebar; `administration` is the group of the four Administration pages. */
export type MenuKey = 'dashboard' | 'admissions' | 'seminarians' | 'formation' | 'evaluations' | 'academics' | 'internships' | 'milestones' | 'reports' | 'administration'
//#endregion

//#region Organization
export interface Seminary {
  id: number
  name: string
  abbreviation: string
  type: SeminaryType
  ownerType: OwnerType
  owner: string
  province: string | null
  locatedIn: string
  stagesOffered: FormationStage[]
  address: string
  city: string
  state: string
  country: string
  phone: string
  email: string
  website: string
  academicYear: string
  currentSemester: string
  status: 'Active'
}

export interface Sponsor {
  id: number
  name: string
  type: SponsorType
  /** The Bishop (diocesan) or Provincial (religious) who decides. */
  approvalAuthority: string
  vocationDirector: string
  contactEmail: string
}
//#endregion

//#region People
export interface StaffMember {
  id: number
  title: string
  firstName: string
  lastName: string
  email: string
  phone: string
  roles: StaffRole[]
  groups: PermissionGroup[]
  confidential: boolean
  startDate: string
  endDate: string | null
  /** "Added Here", or the congregation that assigned a religious staff member. */
  source: string
  seminaryIds: number[]
  /** The menus ticked for this person on User Rights (an Admin always has every menu). */
  menuRights: MenuKey[]
  /** Course codes this person teaches (Faculty). */
  courses: string[]
}

export interface Seminarian {
  id: number
  seminaryId: number
  title: string
  firstName: string
  lastName: string
  email: string
  dateOfBirth: string
  sponsorId: number
  path: FormationPath
  stage: FormationStage
  yearLevel: string
  formatorId: number | null
  spiritualDirector: string | null
  spiritualDirectorStaffId: number | null
  status: SeminarianStatus
  /** The congregation's own stage for a religious seminarian (read only here). */
  religiousStage: string | null
  /** Signs in to the Seminarian pages. */
  hasAccount: boolean
}
//#endregion

//#region Admissions
export type ApplicationStatus = 'New' | 'Missing Items' | 'Ready' | 'Accepted' | 'Returned'
export type ApplicationSource = 'Sent From Sponsor' | 'Paper Application'
export type ChecklistStatus = 'Received' | 'Missing' | 'Waived'

export interface ChecklistItem {
  key: string
  label: string
  required: boolean
  /** Needs the Confidential Documents right (the psychological report). */
  restricted: boolean
  status: ChecklistStatus
  fileName: string | null
  note: string | null
}

export interface ActivityEntry {
  at: string
  by: string
  text: string
}

export interface EducationRow {
  school: string
  program: string
  years: string
}

export interface Guardian {
  name: string
  email: string
  phone: string
}

export interface Application {
  id: number
  seminaryId: number
  code: string
  firstName: string
  lastName: string
  dateOfBirth: string
  email: string
  phone: string
  address: string
  city: string
  state: string
  parish: string
  sponsorId: number
  sponsorContact: string
  path: FormationPath
  startYear: string
  source: ApplicationSource
  receivedOn: string
  status: ApplicationStatus
  checklist: ChecklistItem[]
  activity: ActivityEntry[]
  education: EducationRow[]
  priorFormation: string
  startingStageOther: boolean
  startingStageReason: string
  guardian: Guardian | null
  returnReason: string | null
  seminarianId: number | null
}
//#endregion

//#region Settings
export interface YearLevel {
  id: number
  order: number
  name: string
  stage: FormationStage
}

export interface GradeScaleRow {
  id: number
  order: number
  grade: string
  description: string
  passing: boolean
}

export interface NamedItem {
  id: number
  name: string
}

export interface ReasonCategory {
  id: number
  name: string
  appliesTo: string[]
}

export type SiteType = 'Parish' | 'Hospital' | 'School' | 'Prison' | 'Other'

export interface InternshipSite {
  id: number
  name: string
  type: SiteType
  address: string
  supervisorName: string
  supervisorEmail: string
  supervisorPhone: string
  usesParishPortal: boolean
  approvedForSponsorIds: number[]
}

export interface EvaluationDimension {
  name: string
  criteria: string[]
}

export interface EvaluationTemplate {
  version: number
  savedOn: string
  ratingScale: string[]
  dimensions: EvaluationDimension[]
  narrativeFields: string[]
  recommendations: string[]
}

export interface Prerequisites {
  philosophyCredits: number
  theologyCredits: number
}

export interface SeminarySettings {
  yearLevels: YearLevel[]
  gradeScale: GradeScaleRow[]
  courseAreas: NamedItem[]
  prerequisites: Prerequisites
  template: EvaluationTemplate
  sites: InternshipSite[]
  reasons: ReasonCategory[]
  retentionYears: number
}
//#endregion

//#region Activity
export type AuditAction = 'Sign In' | 'Create' | 'Edit' | 'Release' | 'Sensitive View' | 'Refused Request'

export interface AuditEntry {
  id: number
  seminaryId: number
  at: string
  user: string
  role: string
  group: string
  action: AuditAction
  record: string
  details: string
}

export type NotificationType = 'Application' | 'Task' | 'Due Date' | 'Sent Back' | 'Released' | 'Acknowledged' | 'Milestone' | 'Status'

export interface NotificationEntry {
  id: number
  seminaryId: number
  type: NotificationType
  text: string
  at: string
  read: boolean
  to: string
  /** The one account it is for (`seminarian-1`), or null for the staff of the seminary. */
  accountKey: string | null
}

/** In-app and e-mail (mock) choices of one account, per type of notification. */
export type NotificationPreferences = Record<NotificationType, { inApp: boolean; email: boolean }>

export type TaskType = 'Draft To Write' | 'Vote' | 'Signature' | 'Approval' | 'Review' | 'Grade Entry'

export interface TaskEntry {
  id: number
  seminaryId: number
  task: string
  seminarianId: number | null
  type: TaskType
  dueDate: string
  status: 'Open' | 'In Progress'
  to: string
  /** Who sees it: staff ids. */
  staffIds: number[]
  /** A formation-decision task is hidden from an Admin without that group. */
  formationDecision: boolean
}

//#endregion

//#region Seminarian Record (Phase 4)
export type ConsentStatus = 'Signed' | 'Revoked' | 'Not Signed'
export type MilestoneName = 'Candidacy' | 'Lector' | 'Acolyte' | 'Diaconate' | 'Priesthood'
export const MILESTONES: readonly MilestoneName[] = ['Candidacy', 'Lector', 'Acolyte', 'Diaconate', 'Priesthood']

export interface StageHistoryEntry {
  stage: FormationStage
  yearLevel: string
  start: string
  end: string | null
  /** Days of leave inside this stage (they do not count as time in stage). */
  pausedDays: number
}

export interface HistoryEntry {
  at: string
  by: string
  text: string
}

export interface LeaveInfo {
  start: string
  expectedReturn: string
  awaitingSponsor: boolean
}

/** Everything about a seminarian beyond the list row: personal details (owned by the sponsor), stage history, documents, consent, milestones. Keyed by seminarian id in `db.records`. */
export interface SeminarianRecord {
  seminarianId: number
  phone: string
  address: string
  city: string
  state: string
  parish: string
  baptismDate: string
  confirmationDate: string
  guardian: Guardian | null
  consent: ConsentStatus
  consentDate: string | null
  stageHistory: StageHistoryEntry[]
  spiritualDirectorStart: string | null
  spiritualDirectorEnd: string | null
  documents: ChecklistItem[]
  history: HistoryEntry[]
  leave: LeaveInfo | null
  /** Credits earned before this seminary (transcripts received at admission); they count for the theology prerequisites. */
  priorCredits: { philosophy: number; theology: number }
  /** The congregation's formation path of a religious seminarian, in order (read only here); `religiousStage` on the row is the current one. */
  religiousPath: string[] | null
  /** The date each milestone was received (instituted, admitted, ordained), or null. */
  milestones: Record<MilestoneName, string | null>
  perpetualVows: string | null
  celibacyPromise: boolean
  /** Minor seminary transition, when one was recorded. */
  transition: { from: string; to: string; date: string; completed: boolean; recommendation: string; newPath: string } | null
}
//#endregion

//#region Formation (Phase 5)
export type ProposalStatus = 'Pending' | 'Approved' | 'Rejected'

export interface StageProposal {
  id: number
  seminaryId: number
  seminarianId: number
  fromStage: FormationStage
  toStage: FormationStage
  yearLevel: string
  effectiveDate: string
  note: string
  proposedBy: string
  proposedById: number
  proposedOn: string
  status: ProposalStatus
  decidedBy: string | null
  decidedOn: string | null
  reason: string | null
  /** A skipped stage or another start: needs a written reason and the sponsor's approval. */
  skip: boolean
  sponsorApproval: boolean
}
//#endregion

//#region Evaluations (Phase 6)
export type EvaluationStatus = 'Draft' | 'Faculty Review' | 'Sent Back' | 'Admin Signed' | 'Seminarian Read' | 'Released' | 'Acknowledged'
export type SelfEvaluationStatus = 'Pending' | 'Submitted' | 'Waived'
export type FacultyVote = 'Advance' | 'Advance With Conditions' | 'Repeat Or Extend' | 'Concerns'
export type CycleType = 'Annual' | 'Mid-Year'

export interface EvaluationCycle {
  id: number
  seminaryId: number
  type: CycleType
  year: string
  templateVersion: number
  selfDue: string
  draftDue: string
  reviewClose: string
  openedOn: string
  openedBy: string
}

export interface DimensionEntry {
  /** Rating (1 to 5) per criterion of the template. */
  ratings: Record<string, number>
  strengths: string
  growth: string
}

export interface SelfEvaluation {
  status: SelfEvaluationStatus
  waiveReason: string | null
  submittedOn: string | null
  /** Per dimension: his own rating (1 to 5) and narrative. */
  dimensions: Record<string, { rating: number; narrative: string }>
  goalsReview: string
}

export interface Signature {
  name: string
  on: string
}

export interface EvaluationVote {
  staffId: number
  name: string
  vote: FacultyVote
  comment: string
  at: string
}

export interface EvaluationComment {
  staffId: number
  name: string
  text: string
  at: string
}

export interface EvaluationRecord {
  id: number
  seminaryId: number
  cycleId: number
  seminarianId: number
  version: number
  /** The id of the released evaluation this one corrects (v2), or null. */
  correctionOf: number | null
  status: EvaluationStatus
  dueDate: string
  draftAuthorId: number | null
  dimensions: Record<string, DimensionEntry>
  goals: string
  lastYearGoals: string
  selfEvaluation: SelfEvaluation
  votes: EvaluationVote[]
  comments: EvaluationComment[]
  reviewClosed: boolean
  sentBackComments: string | null
  recommendation: string | null
  signatures: { formator: Signature | null; admin: Signature | null; seminarian: Signature | null }
  seminarianResponse: string | null
  refusedToSign: boolean
  releasedOn: string | null
  releasedTo: string | null
  acknowledgedBy: string | null
  acknowledgedOn: string | null
  sponsorReply: string | null
  activity: ActivityEntry[]
}
//#endregion

//#region Academics (Phase 7)
export type Term = 'Fall' | 'January Term' | 'Spring' | 'Summer'
export type SemesterStatus = 'Open' | 'Grading' | 'Locked'

export interface Semester {
  id: number
  seminaryId: number
  year: string
  term: Term
  start: string
  end: string
  status: SemesterStatus
}

export interface Enrollment {
  seminarianId: number
  /** A grade of the seminary's grade scale, 'I' (incomplete, set when a semester is locked with missing grades), or null. */
  grade: string | null
  comment: string
  savedOn: string | null
}

export interface CourseOffering {
  id: number
  seminaryId: number
  semesterId: number
  code: string
  title: string
  area: string
  credits: number
  facultyId: number
  yearLevels: string[]
  enrollments: Enrollment[]
  submitted: boolean
}

export interface TranscriptRelease {
  seminarianId: number
  releasedOn: string
  releasedTo: string
  by: string
}
//#endregion

//#region Internships (Phase 8)
export type PlacementStatus = 'Proposed' | 'Sponsor Approved' | 'Running' | 'Final Submitted' | 'Reviewed'
export type SupervisorChannel = 'Parish Portal' | 'Emailed Link' | 'External Upload'

export interface WeeklyLog {
  id: number
  week: number
  dates: string
  hours: number
  activities: string
  reflection: string
  confirmed: boolean
  enteredOn: string
}

export interface SupervisorEvaluation {
  kind: 'Mid-Point' | 'Final'
  status: 'Not Sent' | 'Sent' | 'Submitted' | 'Attached'
  sentOn: string | null
  submittedOn: string | null
  /** Rating (1 to 5) per pastoral skill. */
  ratings: Record<string, number>
  narrative: string
  recommendation: string
  supervisor: string
  attachment: string | null
}

export interface Placement {
  id: number
  seminaryId: number
  seminarianId: number
  siteId: number
  siteName: string
  siteType: string
  supervisorName: string
  supervisorEmail: string
  supervisorPhone: string
  channel: SupervisorChannel
  term: string
  start: string
  end: string
  weeklyTarget: number
  totalTarget: number
  goals: string
  status: PlacementStatus
  sponsorApproval: { by: string; on: string } | null
  logs: WeeklyLog[]
  evaluations: SupervisorEvaluation[]
  review: { comment: string; by: string; on: string; attachToEvaluation: boolean } | null
  activity: ActivityEntry[]
}
//#endregion

//#region Milestones (Phase 9)
export type PetitionStatus = 'Petitioned' | 'Voting' | 'Sent To Sponsor' | 'Called' | 'Deferred' | 'Not Called' | 'Received'
export type MilestoneVote = 'Recommend' | 'Recommend With Reservations' | 'Do Not Recommend'

export interface PetitionDocument {
  key: string
  label: string
  received: boolean
}

export interface Petition {
  id: number
  seminaryId: number
  seminarianId: number
  milestone: MilestoneName
  petitionDate: string
  /** The planned ceremony date the canonical checks are measured against (age, intervals). */
  plannedDate: string
  letter: string
  status: PetitionStatus
  votingOpen: boolean
  votes: { staffId: number; name: string; vote: MilestoneVote; comment: string; at: string }[]
  documents: PetitionDocument[]
  recommendation: string | null
  sentOn: string | null
  decision: { result: 'Called' | 'Deferred' | 'Not Called'; by: string; on: string; note: string } | null
  ceremony: { date: string; place: string; minister: string; dimissorial: { issuedBy: string; date: string; file: string } | null } | null
  activity: ActivityEntry[]
}
//#endregion
