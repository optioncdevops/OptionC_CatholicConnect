import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { TODAY } from '@prototype'
import type {
  CycleType, DraftInput, DraftValues, EvaluationDetail, EvaluationRow, EvaluationStatus, EvaluationsTab, EvaluationTemplate, OpenCycleInput, OpenCycleValues,
} from '../types/Evaluations.types'

export const EVALUATIONS_PATHS = { list: '/evaluations', details: '/evaluation-details', report: '/evaluation-report' } as const

export const EVALUATIONS_TABS: readonly EvaluationsTab[] = ['All', 'Draft', 'Faculty Review', 'Sent Back', 'Admin Signed', 'Seminarian Read', 'Released', 'Acknowledged']

/** Status colours shared by every module: grey draft, blue in progress, amber waiting or sent back, green released. */
export const STATUS_TONE: Record<EvaluationStatus, BadgeTone> = {
  Draft: 'neutral', 'Faculty Review': 'info', 'Sent Back': 'warning', 'Admin Signed': 'primary', 'Seminarian Read': 'warning', Released: 'success', Acknowledged: 'success',
}

export const SELF_TONE: Record<string, BadgeTone> = { Pending: 'warning', Submitted: 'success', Waived: 'neutral' }

/** The eight steps of an evaluation, in order. */
export const EVALUATION_STEPS = ['Open Cycle', 'Self-Evaluation', 'Formator Draft', 'Faculty Review', 'Admin Review And Sign', 'Seminarian Reads', 'Release', 'Sponsor Acknowledges']

/** The step the evaluation is on (zero-based; every step is done once the sponsor has acknowledged). */
export function stepOf(evaluation: Pick<EvaluationDetail, 'status' | 'reviewClosed' | 'selfEvaluation'>): number {
  switch (evaluation.status) {
    case 'Draft': return evaluation.selfEvaluation.status === 'Pending' ? 1 : 2
    case 'Sent Back': return 2
    case 'Faculty Review': return evaluation.reviewClosed ? 4 : 3
    case 'Admin Signed': return 5
    case 'Seminarian Read': return 6
    case 'Released': return 7
    case 'Acknowledged': return 8
  }
}

export const CYCLE_TYPE_OPTIONS: FieldOption[] = (['Annual', 'Mid-Year'] satisfies CycleType[]).map((type) => ({ value: type, label: type }))

export const SCOPE_OPTIONS: FieldOption[] = [
  { value: 'all', label: 'All Active Seminarians' },
  { value: 'stage', label: 'By Stage' },
  { value: 'yearLevel', label: 'By Year Level' },
  { value: 'pick', label: 'Pick Seminarians' },
]

export const VOTE_OPTIONS: FieldOption[] = ['Advance', 'Advance With Conditions', 'Repeat Or Extend', 'Concerns'].map((vote) => ({ value: vote, label: vote }))

/** The rating choices of the template ("1 Not Yet Evident" ... "5 Exemplary"), stored as "1" ... "5". */
export const ratingOptions = (template: EvaluationTemplate): FieldOption[] =>
  template.ratingScale.map((label, index) => ({ value: intToText(index + 1), label }))

export const recommendationOptions = (template: EvaluationTemplate): FieldOption[] => template.recommendations.map((item) => ({ value: item, label: item }))

export const EMPTY_OPEN_CYCLE_VALUES = (templateVersion: number): OpenCycleValues => ({
  type: 'Annual', year: '2026-2027', templateVersion: intToText(templateVersion), selfDue: TODAY, draftDue: '', reviewClose: '', scope: 'all', stage: '', yearLevel: '', seminarianIds: [],
})

export const toOpenCycleInput = (values: OpenCycleValues): OpenCycleInput => ({
  type: values.type as CycleType, year: values.year.trim(), templateVersion: toPositiveInt(values.templateVersion) ?? 1, selfDue: values.selfDue, draftDue: values.draftDue,
  reviewClose: values.reviewClose, scope: values.scope as OpenCycleInput['scope'], stage: values.stage, yearLevel: values.yearLevel,
  seminarianIds: values.seminarianIds.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined),
})

/** The draft as the form holds it: every dimension and criterion of the template, with the saved ratings and narratives. */
export function toDraftValues(detail: EvaluationDetail | undefined): DraftValues {
  if (!detail) return { dimensions: [], goals: '' }
  return {
    dimensions: detail.template.dimensions.map((dimension) => {
      const saved = detail.dimensions[dimension.name]
      return {
        name: dimension.name,
        ratings: dimension.criteria.map((criterion) => ({ criterion, rating: saved?.ratings[criterion] ? intToText(saved.ratings[criterion]) : '' })),
        strengths: saved?.strengths ?? '',
        growth: saved?.growth ?? '',
      }
    }),
    goals: detail.goals,
  }
}

export const toDraftInput = (values: DraftValues): DraftInput => ({
  dimensions: Object.fromEntries(values.dimensions.map((dimension) => [dimension.name, {
    ratings: Object.fromEntries(dimension.ratings.flatMap((item) => {
      const rating = toPositiveInt(item.rating)
      return rating === undefined ? [] : [[item.criterion, rating]]
    })),
    strengths: dimension.strengths.trim(),
    growth: dimension.growth.trim(),
  }])),
  goals: values.goals.trim(),
})

/** The rows of a tab and the count of each tab. */
export const rowsOfTab = (rows: readonly EvaluationRow[], tab: EvaluationsTab): EvaluationRow[] => (tab === 'All' ? [...rows] : rows.filter((row) => row.status === tab))
export const countOfTab = (rows: readonly EvaluationRow[], tab: EvaluationsTab): number => rowsOfTab(rows, tab).length

/** The label of a rating ("4 Consistent"), or "-" when none was given. */
export const ratingLabel = (template: EvaluationTemplate, rating: number | undefined): string => (rating ? template.ratingScale[rating - 1] ?? intToText(rating) : '-')
