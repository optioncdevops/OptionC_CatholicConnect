import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { toInputDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  InternshipOption, NewSiteValues, Placement, PlacementFormValues, PlacementInput, SiteInput, SiteOption, SupervisorEvaluation, SupervisorEvaluationInput, SupervisorEvaluationValues,
} from '../types/Internships.types'

export const INTERNSHIPS_PATHS = { list: '/internships', add: '/add-placement', edit: '/edit-placement', details: '/placement-details' } as const

/** The placement status codes of the API (`Placement.Status`). */
export const PLACEMENT_STATUS = { proposed: 1, sponsorApproved: 2, running: 3, finalSubmitted: 4, reviewed: 5 } as const
const PLACEMENT_STATUS_LABEL: Record<number, string> = { 1: 'Proposed', 2: 'Sponsor Approved', 3: 'Running', 4: 'Final Submitted', 5: 'Reviewed' }
const PLACEMENT_TONE: Record<number, BadgeTone> = { 1: 'neutral', 2: 'warning', 3: 'info', 4: 'primary', 5: 'success' }

/** The evaluation methods (`Placement.EvaluationMethod`), terms and supervisor evaluation types of the API. */
const METHOD_LABEL: Record<number, string> = { 1: 'Parish Portal', 2: 'Emailed Link', 3: 'External Evaluation' }
const TERM_LABEL: Record<number, string> = { 1: 'Fall', 2: 'January Term', 3: 'Spring', 4: 'Summer' }
const EVALUATION_TYPE_LABEL: Record<number, string> = { 1: 'Mid-Point', 2: 'Final' }
export const EVALUATION_FINAL = 2

/** The pastoral skills a supervisor rates (the API keeps each skill's name with its rating). */
export const PASTORAL_SKILLS = ['Pastoral Presence', 'Listening And Care', 'Preaching And Teaching', 'Collaboration', 'Reliability'] as const

export const placementStatusLabel = (status: number): string => PLACEMENT_STATUS_LABEL[status] ?? ''
export const placementTone = (status: number): BadgeTone => PLACEMENT_TONE[status] ?? 'neutral'
export const methodLabel = (method: number): string => METHOD_LABEL[method] ?? ''
export const termLabel = (term: number | null): string => (term ? TERM_LABEL[term] ?? '' : '')
export const evaluationTypeLabel = (type: number): string => EVALUATION_TYPE_LABEL[type] ?? ''

export const PLACEMENT_STEPS: string[] = Object.values(PLACEMENT_STATUS_LABEL)

/** The tabs of the list: All ('0') and each status. */
export const INTERNSHIPS_TABS: { key: string; label: string }[] = [{ key: '0', label: 'All' }, ...Object.entries(PLACEMENT_STATUS_LABEL).map(([key, label]) => ({ key, label }))]

export const METHOD_OPTIONS: FieldOption[] = Object.entries(METHOD_LABEL).map(([value, label]) => ({ value, label }))
export const TERM_OPTIONS: FieldOption[] = Object.entries(TERM_LABEL).map(([value, label]) => ({ value, label }))

export const toOptions = (items: readonly InternshipOption[]): FieldOption[] => items.map((item) => ({ value: String(item.id), label: item.name }))

export const siteOptions = (sites: readonly SiteOption[], types: readonly InternshipOption[]): FieldOption[] =>
  sites.map((site) => ({ value: String(site.id), label: site.name, description: types.find((type) => type.id === site.placementTypeId)?.name }))

/** A number of hours as text (hours may have one decimal). */
export const hoursText = (value: number | null | undefined): string => (typeof value === 'number' ? String(value) : '')

/** The status of a supervisor evaluation as shown. */
export const evaluationStatus = (evaluation: SupervisorEvaluation): { label: string; tone: BadgeTone } =>
  (evaluation.submittedAt ? { label: 'Submitted', tone: 'success' } : evaluation.linkSent ? { label: 'Sent', tone: 'warning' } : { label: 'Not Submitted', tone: 'neutral' })

/** The table state and the status tab as the API's page query. */
export const toPlacementQuery = (state: TableState, tab: string): PageQuery & { status?: number } => ({
  pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search), sortBy: state.sorting[0]?.id, sortDescending: state.sorting[0]?.desc,
  status: toPositiveInt(tab),
})

const EMPTY_PLACEMENT_VALUES: PlacementFormValues = {
  seminarianId: '', siteId: '', supervisorName: '', supervisorEmail: '', supervisorPhone: '', evaluationMethod: '', term: '', start: '', end: '', hoursPerWeek: undefined, goals: '',
}

export const toPlacementFormValues = (placement: Placement | null): PlacementFormValues => (placement ? {
  seminarianId: String(placement.seminarianId), siteId: String(placement.siteId), supervisorName: placement.supervisorName ?? '', supervisorEmail: placement.supervisorEmail ?? '',
  supervisorPhone: placement.supervisorPhone ?? '', evaluationMethod: String(placement.evaluationMethod), term: placement.term ? String(placement.term) : '',
  start: toInputDate(placement.startDate), end: toInputDate(placement.endDate), hoursPerWeek: placement.hoursPerWeek ?? undefined, goals: placement.goals ?? '',
} : EMPTY_PLACEMENT_VALUES)

const textOrNull = (text: string): string | null => emptyToUndefined(text) ?? null

export const toPlacementInput = (values: PlacementFormValues): PlacementInput => ({
  seminarianId: toPositiveInt(values.seminarianId) ?? 0, siteId: toPositiveInt(values.siteId) ?? 0, evaluationMethod: toPositiveInt(values.evaluationMethod) ?? 0,
  startDate: values.start, endDate: values.end, term: toPositiveInt(values.term) ?? null, hoursPerWeek: values.hoursPerWeek ?? null, goals: textOrNull(values.goals),
  supervisorName: textOrNull(values.supervisorName), supervisorEmail: textOrNull(values.supervisorEmail), supervisorPhone: textOrNull(values.supervisorPhone),
})

export const EMPTY_SITE_VALUES: NewSiteValues = { name: '', placementTypeId: '', address: '' }
export const toSiteInput = (values: NewSiteValues): SiteInput => ({ name: values.name.trim(), placementTypeId: toPositiveInt(values.placementTypeId) ?? 0, addressLine1: textOrNull(values.address) })

export const EMPTY_SUPERVISOR_EVALUATION: SupervisorEvaluationValues = { submittedByName: '', overallComment: '', ratings: PASTORAL_SKILLS.map(() => '') }
export const toSupervisorEvaluationInput = (type: number, values: SupervisorEvaluationValues): SupervisorEvaluationInput => ({
  evaluationType: type, submittedByName: values.submittedByName.trim(), overallComment: textOrNull(values.overallComment),
  items: PASTORAL_SKILLS.map((skill, index) => ({ skill, ratingId: toPositiveInt(values.ratings[index]) ?? null, comment: null })),
})
