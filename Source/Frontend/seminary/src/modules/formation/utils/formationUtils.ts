import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { PPF_STAGES, TODAY } from '@prototype'
import type { FormationAnswer, FormationFilters, FormationRow, FormationStage, SkipValues, StageGuideEntry, YearLevelChange } from '../types/Formation.types'

/** The prototype's "today" (default effective dates). */
export const FORMATION_TODAY = TODAY

export const EMPTY_FORMATION_FILTERS: FormationFilters = { stage: null, formator: null, yearLevel: null, sponsor: null, pending: null }

export const STAGE_TONE: Record<string, BadgeTone> = { Propaedeutic: 'neutral', Discipleship: 'info', Configuration: 'primary', 'Vocational Synthesis': 'gold', 'Minor Seminary Pathway': 'warning' }

export const RECOMMENDATION_TONE = (recommendation: string | null): BadgeTone =>
  recommendation === 'Advance' ? 'success' : recommendation === 'Advance With Conditions' ? 'info' : recommendation ? 'warning' : 'neutral'

/** The Stage Guide: the stages of the Program of Priestly Formation and the Minor Seminary pathway (URD Section 5). */
export const STAGE_GUIDE: readonly StageGuideEntry[] = [
  { stage: 'Propaedeutic', purpose: 'A year of prayer, community life and human formation before studies; discernment of the call.', length: '1 year', milestones: 'None.', toMoveOn: 'A released evaluation recommending Advance; Admin approval.' },
  { stage: 'Discipleship', purpose: 'Formation as a disciple of Christ; philosophy and undergraduate studies (College or Pre-Theology).', length: '2 to 4 years', milestones: 'Candidacy (usually at the end).', toMoveOn: 'Released evaluation recommending Advance; philosophy 30 and undergraduate theology 12 credit hours.' },
  { stage: 'Configuration', purpose: 'Configuration to Christ the Shepherd; theology studies and pastoral work.', length: '3 to 4 years', milestones: 'Lector, Acolyte, Diaconate.', toMoveOn: 'Released evaluation recommending Advance; diaconate ordination recorded.' },
  { stage: 'Vocational Synthesis', purpose: 'Living as a deacon in pastoral ministry while preparing for priesthood.', length: '6 months to 1 year', milestones: 'Priesthood.', toMoveOn: 'Priestly ordination recorded (closes the formation record).' },
  { stage: 'Minor Seminary Pathway', purpose: 'High school formation; a pathway, not a PPF stage.', length: 'Grades 9 to 12', milestones: 'None.', toMoveOn: 'A Minor Seminary Transition into College or Pre-Theology (Change Status).' },
]

/** The stages of the Stage filter: the PPF stages, and the Minor Seminary pathway only when someone is on it. */
export const stageFilterOptions = (rows: readonly FormationRow[]): FieldOption[] =>
  [...PPF_STAGES, ...(rows.some((row) => row.stage === 'Minor Seminary Pathway') ? ['Minor Seminary Pathway'] : [])].map((stage) => ({ value: stage, label: stage }))

export const PPF_OPTIONS: FieldOption[] = PPF_STAGES.map((stage) => ({ value: stage, label: stage }))

export const PENDING_OPTIONS: FieldOption[] = [{ value: 'yes', label: 'Has Pending Proposal' }, { value: 'no', label: 'No Pending Proposal' }]

const unique = (values: readonly string[]): FieldOption[] => [...new Set(values)].sort().map((value) => ({ value, label: value }))

export const sponsorOptions = (rows: readonly FormationRow[]): FieldOption[] => unique(rows.map((row) => row.sponsor))

export const yearLevelOptions = (answer: FormationAnswer | undefined, stage?: string): FieldOption[] =>
  (answer?.yearLevels ?? []).filter((level) => !stage || level.stage === stage).map(({ value, label }) => ({ value, label }))

export function filterFormation(rows: readonly FormationRow[], filters: FormationFilters): FormationRow[] {
  return rows.filter((row) => (!filters.stage || row.stage === filters.stage)
    && (!filters.formator || String(row.formatorId ?? '') === filters.formator)
    && (!filters.yearLevel || row.yearLevel === filters.yearLevel)
    && (!filters.sponsor || row.sponsor === filters.sponsor)
    && (!filters.pending || (filters.pending === 'yes') === (row.pendingProposalId !== null)))
}

/** The next year level of each seminarian in the order of Settings (the last one stays). */
export function nextYearLevels(rows: readonly FormationRow[], answer: FormationAnswer | undefined): YearLevelChange[] {
  const levels = [...(answer?.yearLevels ?? [])].sort((a, b) => a.order - b.order)
  return rows.filter((row) => row.status === 'Active').map((row) => {
    const index = levels.findIndex((level) => level.value === row.yearLevel)
    const next = index >= 0 ? levels[index + 1] : undefined
    return { seminarianId: row.id, yearLevel: next && next.stage === row.stage ? next.value : row.yearLevel }
  })
}

export const EMPTY_SKIP_VALUES: SkipValues = { toStage: '', yearLevel: '', effectiveDate: TODAY, reason: '', sponsorApproval: false }

export const asStage = (value: string): FormationStage => value as FormationStage
