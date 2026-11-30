export type {
  ChangeStatusInput, ProfileEvaluation, ProfileMilestone, ProfilePlacement, SeminarianLookups, SeminarianProfile, SeminarianRow, StageHistoryRow, StatusAction,
} from '@prototype/api/seminariansApi'
export type { CompletedCourse } from '@prototype/derive'
export type { ChecklistItem, SeminarianStatus } from '@prototype'

/** The tabs of the profile. */
export type ProfileTab = 'personal' | 'sponsor' | 'formation' | 'evaluations' | 'academics' | 'internships' | 'milestones' | 'documents' | 'history'

/** The filters of the list. */
export interface SeminarianFilters {
  stage: string | null
  yearLevel: string | null
  sponsor: string | null
  formator: string | null
  status: string | null
}

/** The Change Status dialog. */
export interface ChangeStatusValues {
  action: string
  effectiveDate: string
  reasonCategory: string
  summary: string
  expectedReturn: string
  fromSeminary: string
  toSeminary: string
  completed: boolean
  recommendation: string
  newPath: string
  notContinuing: boolean
  notContinuingReason: string
}
