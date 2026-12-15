import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { FormationFilters, FormationLookups, FormationQuery, FormationRow, ProposalCheck, SkipValues, StageGuideEntry, YearLevelChange } from '../types/Formation.types'

/** The stages of Seminary.Stage: 1 to 4 the PPF stages, 5 the Minor Seminary pathway (mirror `SetupLimits`). */
export const STAGE_ID = Object.freeze({ firstPpf: 1, lastPpf: 4, minorPathway: 5 } as const)

/** Seminarian status 1 Active and 2 On Leave (the backend values). */
export const SEMINARIAN_STATUS = Object.freeze({ active: 1, onLeave: 2 } as const)

/** The tabs of Formation, kept in the address (`?tab=`). */
export const FORMATION_TABS = Object.freeze({ seminarians: 'seminarians', proposals: 'proposals' } as const)

export const EMPTY_FORMATION_FILTERS: FormationFilters = { stage: null, formator: null, yearLevel: null, pending: null }

export const STAGE_TONE: Record<number, BadgeTone> = { 1: 'neutral', 2: 'info', 3: 'primary', 4: 'gold', 5: 'warning' }

export const stageTone = (stageId: number | null | undefined): BadgeTone => (stageId ? STAGE_TONE[stageId] ?? 'neutral' : 'neutral')

/** The evaluation recommendations (1 Advance to 6 Withdrawal, the backend values). */
export const RECOMMENDATION_LABEL: Record<number, string> = {
  1: 'Advance', 2: 'Advance With Conditions', 3: 'Repeat Or Extend', 4: 'Recommend For A Milestone', 5: 'Leave Of Absence', 6: 'Withdrawal',
}

export const RECOMMENDATION_TONE = (recommendation: number | null): BadgeTone =>
  recommendation === 1 ? 'success' : recommendation === 2 ? 'info' : recommendation ? 'warning' : 'neutral'

/** The Stage Guide: the stages of the Program of Priestly Formation and the Minor Seminary pathway (URD Section 5). */
export const STAGE_GUIDE: readonly StageGuideEntry[] = [
  { stageId: 5, stage: 'Minor Seminary Pathway', purpose: 'High school formation; a pathway, not a PPF stage.', length: 'Grades 9 to 12', milestones: 'None.', toMoveOn: 'A Minor Seminary Transition into College or Pre-Theology (Change Status).' },
  { stageId: 1, stage: 'Propaedeutic', purpose: 'A year of prayer, community life and human formation before studies; discernment of the call.', length: '1 year', milestones: 'None.', toMoveOn: 'A released evaluation recommending Advance; Admin approval.' },
  { stageId: 2, stage: 'Discipleship', purpose: 'Formation as a disciple of Christ; philosophy and undergraduate studies (College or Pre-Theology).', length: '2 to 4 years', milestones: 'Candidacy (usually at the end).', toMoveOn: 'Released evaluation recommending Advance; philosophy 30 and undergraduate theology 12 credit hours.' },
  { stageId: 3, stage: 'Configuration', purpose: 'Configuration to Christ the Shepherd; theology studies and pastoral work.', length: '3 to 4 years', milestones: 'Lector, Acolyte, Diaconate.', toMoveOn: 'Released evaluation recommending Advance; diaconate ordination recorded.' },
  { stageId: 4, stage: 'Vocational Synthesis', purpose: 'Living as a deacon in pastoral ministry while preparing for priesthood.', length: '6 months to 1 year', milestones: 'Priesthood.', toMoveOn: 'Priestly ordination recorded (closes the formation record).' },
]

export const PENDING_OPTIONS: FieldOption[] = [{ value: 'yes', label: 'Has Pending Proposal' }]

const toOptions = (items: readonly { id: number; name: string }[]): FieldOption[] => items.map((item) => ({ value: String(item.id), label: item.name }))

export const stageOptions = (lookups: FormationLookups | undefined): FieldOption[] => toOptions(lookups?.stages ?? [])

/** The order of formation: the Minor Seminary pathway, then the PPF stages 1 to 4. */
const STAGE_ORDER: readonly number[] = [STAGE_ID.minorPathway, 1, 2, 3, STAGE_ID.lastPpf]

/** The position of a stage in the order of formation (-1 when unknown or none). */
const stagePosition = (stageId: number | null | undefined): number => (stageId ? STAGE_ORDER.indexOf(stageId) : -1)

/**
 * The PPF stages (1 to 4) an out-of-order change may go to: only stages after the current one (never back), and not the very next one, which is the
 * normal Propose Next Stage. A seminarian with no stage yet may start in any PPF stage. Preview only; the API decides.
 */
export const ppfOptions = (lookups: FormationLookups | undefined, currentStageId: number | null | undefined): FieldOption[] => {
  const current = stagePosition(currentStageId)
  return toOptions((lookups?.stages ?? []).filter((stage) => stage.id >= STAGE_ID.firstPpf && stage.id <= STAGE_ID.lastPpf && (current < 0 || stagePosition(stage.id) > current + 1)))
}

export const formatorOptions = (lookups: FormationLookups | undefined): FieldOption[] => toOptions(lookups?.formators ?? [])

export const staffOptions = (lookups: FormationLookups | undefined): FieldOption[] => toOptions(lookups?.staff ?? [])

export const stageName = (lookups: FormationLookups | undefined, stageId: number | null | undefined): string => lookups?.stages.find((stage) => stage.id === stageId)?.name ?? ''

export const yearLevelOptions = (lookups: FormationLookups | undefined, stageId?: number | null): FieldOption[] =>
  toOptions((lookups?.yearLevels ?? []).filter((level) => !stageId || level.stageId === stageId))

/** Column id -> the sort key of `usp_Formation_Manage` (grid). */
const GRID_SORT: Record<string, string> = { name: 'Name', stage: 'Stage', yearLevel: 'YearLevel', formator: 'Formator', timeInStage: 'TimeInStage' }

/** Column id -> the sort key of the proposals list. */
const PROPOSAL_SORT: Record<string, string> = { seminarian: 'Name', effectiveDate: 'EffectiveDate', proposedBy: 'ProposedAt' }

const pageOf = (state: TableState, sortKeys: Record<string, string>): PageQuery => {
  const sort = state.sorting[0]
  return { pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: state.search.trim() || undefined, sortBy: sort ? sortKeys[sort.id] : undefined, sortDescending: sort?.desc }
}

export const toFormationQuery = (state: TableState, filters: FormationFilters): FormationQuery => ({
  ...pageOf(state, GRID_SORT),
  stageId: toPositiveInt(filters.stage),
  formatorStaffId: toPositiveInt(filters.formator),
  yearLevelId: toPositiveInt(filters.yearLevel),
  pendingOnly: filters.pending === 'yes' ? true : undefined,
})

export const toProposalQuery = (state: TableState): PageQuery => pageOf(state, PROPOSAL_SORT)

/** The query of Start New Academic Year: the first batch of seminarians by name (the API saves at most 100 changes at a time). */
export const NEW_YEAR_QUERY: FormationQuery = { pageNumber: 1, pageSize: 100, sortBy: 'Name' }

/** Time in stage as years, months or days. */
export function timeInStage(days: number | null): string {
  if (days === null) return '-'
  if (days < 31) return `${intToText(days)} ${days === 1 ? 'Day' : 'Days'}`
  const months = Math.floor(days / 30.44)
  if (months < 12) return `${intToText(months)} ${months === 1 ? 'Month' : 'Months'}`
  const years = Math.floor(months / 12)
  const rest = months % 12
  return `${intToText(years)} ${years === 1 ? 'Year' : 'Years'}${rest ? ` ${intToText(rest)} ${rest === 1 ? 'Month' : 'Months'}` : ''}`
}

/** The value a check shows: what he has of what is needed, the recommendation, or the day. */
export function checkDetail(check: ProposalCheck, formatDay: (day: string) => string): string {
  if (check.need !== null) return `${String(check.have ?? 0)} / ${String(check.need)}`
  if (check.recommendation !== null) return RECOMMENDATION_LABEL[check.recommendation] ?? '-'
  if (check.on) return formatDay(check.on)
  return check.passed ? 'Met' : 'Not Met'
}

/** The next year level of each active seminarian in the order of Settings (the last one of his stage stays). */
export function nextYearLevels(rows: readonly FormationRow[], lookups: FormationLookups | undefined): YearLevelChange[] {
  const levels = lookups?.yearLevels ?? []
  return rows.filter((row) => row.status === SEMINARIAN_STATUS.active && row.yearLevelId !== null).map((row) => {
    const index = levels.findIndex((level) => level.id === row.yearLevelId)
    const next = index >= 0 ? levels[index + 1] : undefined
    return { seminarianId: row.id, yearLevelId: next && next.stageId === row.stageId ? next.id : row.yearLevelId ?? 0 }
  })
}

export const emptySkipValues = (): SkipValues => ({ stageId: '', yearLevelId: '', effectiveDate: todayIsoDate(), reason: '', sponsorApprovedBy: '', sponsorApprovedOn: todayIsoDate() })
