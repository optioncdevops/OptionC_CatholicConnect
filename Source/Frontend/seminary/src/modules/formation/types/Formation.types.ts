import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One option of a Formation list (a stage, a Formator, a staff member). */
export interface FormationOption {
  id: number
  name: string
}

/** One year level of Settings, with the stage it belongs to. */
export interface YearLevelOption extends FormationOption {
  stageId: number
}

/** The lists of the Formation page and what the caller may do (`GetFormationLookups`). */
export interface FormationLookups {
  caller: { isAdmin: boolean; canDecide: boolean }
  stages: FormationOption[]
  yearLevels: YearLevelOption[]
  formators: FormationOption[]
  staff: FormationOption[]
}

/** One row of the Formation grid (`GetFormation`). */
export interface FormationRow {
  id: number
  sponsorName: string | null
  yearLevel: string | null
  seminarianNumber: string
  name: string
  stageId: number | null
  stageName: string | null
  yearLevelId: number | null
  formatorStaffId: number | null
  formatorName: string | null
  /** Seminarian status: 1 Active, 2 On Leave, ... */
  status: number
  daysInStage: number | null
  /** The last released recommendation: 1 Advance to 6 Withdrawal. */
  lastRecommendation: number | null
  pendingProposalId: number | null
  pendingLeaveId: number | null
  spiritualDirector: string | null
  nextStageId: number | null
  /** 0 when the caller may propose the next stage. */
  proposeBlock: number
  proposeReason: string | null
}

/** The grid query: paging, search, sort and the filters. */
export interface FormationQuery extends PageQuery {
  stageId?: number
  formatorStaffId?: number
  yearLevelId?: number
  pendingOnly?: boolean
}

/** One stage proposal waiting for approval (`GetFormationProposals`). */
export interface ProposalRow {
  id: number
  sponsorName: string | null
  yearLevel: string | null
  seminarianId: number
  seminarianName: string
  fromStageName: string | null
  toStageId: number
  toStageName: string
  effectiveDate: string | null
  note: string | null
  proposedBy: string | null
  proposedAt: string | null
}

/** One check of a stage move (`GetProposalChecks`). */
export interface ProposalCheck {
  checkType: number
  label: string
  passed: boolean
  have: number | null
  need: number | null
  recommendation: number | null
  on: string | null
}

/** The stage, year level and day a move takes effect. */
export interface StageMoveInput {
  seminarianId: number
  stageId: number
  yearLevelId: number | null
  effectiveDate: string
}

export interface ProposeInput extends StageMoveInput {
  note: string | null
}

export interface SkipInput extends StageMoveInput {
  reason: string
  sponsorApprovedBy: string
  sponsorApprovedOn: string
}

export interface AssignFormatorInput {
  seminarianIds: number[]
  staffId: number
  fromDate: string
}

export interface SpiritualDirectorInput {
  seminarianId: number
  staffId: number | null
  directorName: string | null
  fromDate: string
  toDate: string | null
}

export interface YearLevelChange {
  seminarianId: number
  yearLevelId: number
}

/** The filters of the Formation grid (the option values as text). */
export interface FormationFilters {
  stage: string | null
  formator: string | null
  yearLevel: string | null
  pending: string | null
}

export interface ProposeValues {
  yearLevelId: string
  effectiveDate: string
  note: string
}

export interface ReasonValues {
  reason: string
}

export interface SpiritualDirectorValues {
  staffId: string
  name: string
  start: string
  end: string
}

export interface YearLevelValues {
  yearLevelId: string
}

export interface FormatorValues {
  formatorId: string
  fromDate: string
}

export interface SkipValues {
  stageId: string
  yearLevelId: string
  effectiveDate: string
  reason: string
  sponsorApprovedBy: string
  sponsorApprovedOn: string
}

/** One stage of the Stage Guide (URD Section 5). */
export interface StageGuideEntry {
  stageId: number
  stage: string
  purpose: string
  length: string
  milestones: string
  toMoveOn: string
}
