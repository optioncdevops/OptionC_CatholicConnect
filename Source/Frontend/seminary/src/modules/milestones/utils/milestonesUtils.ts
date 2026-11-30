import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { MILESTONES, TODAY } from '@prototype'
import type {
  CeremonyInput, CeremonyValues, DecisionInput, DecisionValues, MilestoneFilters, MilestoneVote, MilestonesTab, PetitionDetail, PetitionRow, PetitionStatus,
} from '../types/Milestones.types'

export const MILESTONES_PATHS = { list: '/milestones', details: '/petition-details' } as const

export const MILESTONES_TABS: readonly MilestonesTab[] = ['All', 'Petitioned', 'Voting', 'Sent To Sponsor', 'Called', 'Deferred', 'Not Called', 'Received']

/** Status colours shared by every module: grey new, blue in progress, amber waiting, green done, red refused. */
export const PETITION_TONE: Record<PetitionStatus, BadgeTone> = {
  Petitioned: 'neutral', Voting: 'info', 'Sent To Sponsor': 'warning', Called: 'success', Deferred: 'warning', 'Not Called': 'danger', Received: 'success',
}

export const VOTE_TONE: Record<MilestoneVote, BadgeTone> = { Recommend: 'success', 'Recommend With Reservations': 'warning', 'Do Not Recommend': 'danger' }

export const VOTE_OPTIONS: FieldOption[] = (['Recommend', 'Recommend With Reservations', 'Do Not Recommend'] satisfies MilestoneVote[]).map((vote) => ({ value: vote, label: vote }))

export const DECISION_OPTIONS: FieldOption[] = ['Called', 'Deferred', 'Not Called'].map((result) => ({ value: result, label: result }))

export const MILESTONE_OPTIONS: FieldOption[] = MILESTONES.map((name) => ({ value: name, label: name }))

export const EMPTY_FILTERS: MilestoneFilters = { milestone: null, year: null }

/** The years petitions were made in, newest first. */
export const yearOptions = (rows: readonly PetitionRow[]): FieldOption[] => [...new Set(rows.map((row) => row.year))].sort().reverse().map((year) => ({ value: year, label: year }))

export const filterPetitions = (rows: readonly PetitionRow[], tab: MilestonesTab, filters: MilestoneFilters): PetitionRow[] =>
  rows.filter((row) => (tab === 'All' || row.status === tab) && (!filters.milestone || row.milestone === filters.milestone) && (!filters.year || row.year === filters.year))

export const countOfTab = (rows: readonly PetitionRow[], tab: MilestonesTab): number => rows.filter((row) => tab === 'All' || row.status === tab).length

/** A priest ordination or diaconate (an ordination needs the minister and, at times, a dimissorial letter). */
export const isOrdination = (petition: Pick<PetitionDetail, 'milestone'>): boolean => petition.milestone === 'Diaconate' || petition.milestone === 'Priesthood'

export const EMPTY_DECISION: DecisionValues = { result: '', on: TODAY, note: '' }

export const toDecisionInput = (values: DecisionValues): DecisionInput => ({ result: values.result as DecisionInput['result'], on: values.on, note: values.note.trim() })

export const toCeremonyValues = (petition: PetitionDetail | undefined): CeremonyValues => ({
  date: petition?.plannedDate ?? '', place: '', minister: '', otherBishop: false, dimissorialIssuedBy: '', dimissorialDate: '', dimissorialFile: '',
})

export const toCeremonyInput = (values: CeremonyValues): CeremonyInput => ({
  date: values.date, place: values.place.trim(), minister: values.minister.trim(), otherBishop: values.otherBishop, dimissorialIssuedBy: values.dimissorialIssuedBy.trim(),
  dimissorialDate: values.dimissorialDate, dimissorialFile: values.dimissorialFile.trim(),
})
