export type { FormationStage } from '@prototype'
export type {
  FormationAnswer, FormationOption, FormationRow, ProposalCheck, ProposalRow, ProposeInput, SkipInput, SpiritualDirectorInput, YearLevelChange,
} from '@prototype/api/formationApi'

/** The filters of the Formation grid. */
export interface FormationFilters {
  stage: string | null
  formator: string | null
  yearLevel: string | null
  sponsor: string | null
  pending: string | null
}

export interface ProposeValues {
  toStage: string
  yearLevel: string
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
  yearLevel: string
}

export interface FormatorValues {
  formatorId: string
}

export interface SkipValues {
  toStage: string
  yearLevel: string
  effectiveDate: string
  reason: string
  sponsorApproval: boolean
}

/** One stage of the Stage Guide (URD Section 5). */
export interface StageGuideEntry {
  stage: string
  purpose: string
  length: string
  milestones: string
  toMoveOn: string
}
