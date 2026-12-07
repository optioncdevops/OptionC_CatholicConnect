import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CeremonyInput, CeremonyValues, DecisionInput, DecisionValues, FactsValues, MilestoneFilters, MilestonesTab, Petition, PetitionFactsInput, PetitionQuery,
} from '../types/Milestones.types'

export const MILESTONES_PATHS = { list: '/milestones', details: '/petition-details' } as const

/** The milestones (1 Candidacy to 5 Priesthood, the backend values). */
export const MILESTONE_NAME: Record<number, string> = { 1: 'Candidacy', 2: 'Lector', 3: 'Acolyte', 4: 'Diaconate', 5: 'Priesthood' }

/** Milestone 4 Diaconate and 5 Priesthood are ordinations (the ordaining bishop and, at times, a dimissorial letter). */
const ORDINATIONS: readonly number[] = [4, 5]

/** The petition statuses (the backend values). */
export const PETITION_STATUS = Object.freeze({ petitioned: 1, voting: 2, sentToSponsor: 3, called: 4, deferred: 5, notCalled: 6, received: 7 } as const)

export const PETITION_STATUS_NAME: Record<number, string> = { 1: 'Petitioned', 2: 'Voting', 3: 'Sent To Sponsor', 4: 'Called', 5: 'Deferred', 6: 'Not Called', 7: 'Received' }

/** Status colours shared by every module: grey new, blue in progress, amber waiting, green done, red refused. */
const PETITION_TONE: Record<number, BadgeTone> = { 1: 'neutral', 2: 'info', 3: 'warning', 4: 'success', 5: 'warning', 6: 'danger', 7: 'success' }

export const petitionTone = (status: number): BadgeTone => PETITION_TONE[status] ?? 'neutral'

export const milestoneName = (milestone: number): string => MILESTONE_NAME[milestone] ?? '-'

export const statusName = (status: number): string => PETITION_STATUS_NAME[status] ?? '-'

/** The tabs: 0 All, then each status. */
export const MILESTONES_TABS: readonly MilestonesTab[] = [0, 1, 2, 3, 4, 5, 6, 7]

export const tabLabel = (tab: MilestonesTab): string => (tab === 0 ? 'All' : statusName(tab))

/** The votes (1 Recommend, 2 Do Not Recommend, 3 Abstain). */
const VOTE_NAME: Record<number, string> = { 1: 'Recommend', 2: 'Do Not Recommend', 3: 'Abstain' }

const VOTE_TONE: Record<number, BadgeTone> = { 1: 'success', 2: 'danger', 3: 'neutral' }

export const voteName = (vote: number | null): string => (vote ? VOTE_NAME[vote] ?? '-' : '-')

export const voteTone = (vote: number): BadgeTone => VOTE_TONE[vote] ?? 'neutral'

/** The Admin's recommendation (1 Recommend, 2 Do Not Recommend). */
export const RECOMMENDATION_OPTIONS: FieldOption[] = [{ value: '1', label: 'Recommend' }, { value: '2', label: 'Do Not Recommend' }]

/** The sponsor's decision (4 Called, 5 Deferred, 6 Not Called). */
export const DECISION_OPTIONS: FieldOption[] = [{ value: '4', label: 'Called' }, { value: '5', label: 'Deferred' }, { value: '6', label: 'Not Called' }]

/** The office of who decided (1 Diocesan Bishop, 2 Provincial). */
export const OFFICE_OPTIONS: FieldOption[] = [{ value: '1', label: 'Diocesan Bishop' }, { value: '2', label: 'Provincial' }]

export const officeName = (office: number | null): string => OFFICE_OPTIONS.find((option) => option.value === String(office))?.label ?? ''

export const VOTE_OPTIONS: FieldOption[] = [{ value: '1', label: 'Recommend' }, { value: '2', label: 'Do Not Recommend' }, { value: '3', label: 'Abstain' }]

export const MILESTONE_OPTIONS: FieldOption[] = Object.entries(MILESTONE_NAME).map(([value, label]) => ({ value, label }))

/** Sponsor type 2 is a congregation (religious). */
export const isReligious = (petition: Pick<Petition, 'sponsorType'>): boolean => petition.sponsorType === 2

export const sponsorTypeName = (petition: Pick<Petition, 'sponsorType'>): string => (isReligious(petition) ? 'Religious' : 'Diocesan')

export const EMPTY_FILTERS: MilestoneFilters = { milestone: null }

/** Column id -> the sort key of `usp_Milestone_Manage` (list). */
const SORT_KEYS: Record<string, string> = { seminarian: 'Seminarian', milestone: 'Milestone', petitionDate: 'PetitionDate', status: 'Status' }

export const toPetitionQuery = (state: TableState, tab: MilestonesTab, filters: MilestoneFilters): PetitionQuery => {
  const sort = state.sorting[0]
  return {
    pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search), sortBy: sort ? SORT_KEYS[sort.id] : undefined, sortDescending: sort?.desc,
    milestone: toPositiveInt(filters.milestone), status: tab === 0 ? undefined : tab,
  }
}

/** A priest ordination or diaconate (an ordination needs the ordaining bishop and, at times, a dimissorial letter). */
export const isOrdination = (petition: Pick<Petition, 'milestone'>): boolean => ORDINATIONS.includes(petition.milestone)

const day = (value: string | null): string => value?.slice(0, 10) ?? ''
const orNull = (value: string): string | null => (value.trim() === '' ? null : value.trim())

export const toFactsValues = (petition: Petition): FactsValues => ({
  declarationOfFreedomOn: day(petition.declarationOfFreedomOn), retreatDate: day(petition.retreatDate), retreatPlace: petition.retreatPlace ?? '',
  certificatesReceivedOn: day(petition.certificatesReceivedOn), scrutinyOn: day(petition.scrutinyOn),
  vowsOrCelibacyOn: day(isReligious(petition) ? petition.perpetualVowsOn : petition.celibacyPromiseOn),
})

/** The facts as the API takes them; the planned date and the letter are sent back unchanged. */
export const toFactsInput = (petition: Petition, values: FactsValues): PetitionFactsInput => ({
  id: petition.id, plannedDate: petition.plannedDate, petitionLetter: petition.petitionLetter,
  declarationOfFreedomOn: orNull(values.declarationOfFreedomOn), retreatDate: orNull(values.retreatDate), retreatPlace: orNull(values.retreatPlace),
  certificatesReceivedOn: orNull(values.certificatesReceivedOn), scrutinyOn: orNull(values.scrutinyOn),
  celibacyPromiseOn: isReligious(petition) ? petition.celibacyPromiseOn : orNull(values.vowsOrCelibacyOn),
  perpetualVowsOn: isReligious(petition) ? orNull(values.vowsOrCelibacyOn) : petition.perpetualVowsOn,
})

export const emptyDecision = (petition: Petition): DecisionValues => ({ decision: '', authorityName: '', authorityOffice: isReligious(petition) ? '2' : '1', decisionDate: todayIsoDate(), note: '' })

export const toDecisionInput = (id: number, values: DecisionValues): DecisionInput => ({
  id, decision: toPositiveInt(values.decision) ?? 0, authorityName: values.authorityName.trim(), authorityOffice: toPositiveInt(values.authorityOffice) ?? 0,
  decisionDate: values.decisionDate, note: orNull(values.note),
})

export const toCeremonyValues = (petition: Petition): CeremonyValues => ({
  date: day(petition.plannedDate), place: '', minister: '', otherBishop: false, dimissorialIssuedBy: '', dimissorialDate: '',
})

/** The dimissorial letter is sent only when it is needed (the API wants it complete or empty). */
export const toCeremonyInput = (id: number, values: CeremonyValues, needsDimissorial: boolean): CeremonyInput => ({
  id, ceremonyDate: values.date, ceremonyPlace: orNull(values.place), bishopName: orNull(values.minister), bishopSee: null, otherBishop: values.otherBishop,
  dimissorialIssuedBy: needsDimissorial ? orNull(values.dimissorialIssuedBy) : null, dimissorialDate: needsDimissorial ? orNull(values.dimissorialDate) : null,
})
