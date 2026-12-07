import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, idToText, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  AnswerEntry, CompletedCourse, Criterion, DraftInput, DraftValues, EvaluationDetail, EvaluationLookups, EvaluationQuery, EvaluationStatus, EvaluationsTab, OpenCycleInput, OpenCycleValues,
} from '../types/Evaluations.types'

export const EVALUATIONS_PATHS = { list: '/evaluations', openCycle: '/open-cycle', details: '/evaluation-details', report: '/evaluation-report' } as const

/** The tabs of the list and the status each one filters on (the API's `Status`). */
export const EVALUATIONS_TABS: readonly { tab: EvaluationsTab; status?: EvaluationStatus }[] = [
  { tab: 'All' }, { tab: 'Draft', status: 1 }, { tab: 'Faculty Review', status: 2 }, { tab: 'Sent Back', status: 3 }, { tab: 'Admin Signed', status: 4 },
  { tab: 'Seminarian Read', status: 5 }, { tab: 'Released', status: 6 }, { tab: 'Acknowledged', status: 7 },
]

/** The label of each evaluation status (1 to 7). */
export const STATUS_LABEL: Record<EvaluationStatus, string> = {
  1: 'Draft', 2: 'Faculty Review', 3: 'Sent Back', 4: 'Admin Signed', 5: 'Seminarian Read', 6: 'Released', 7: 'Acknowledged',
}

/** Status colours shared by every module: grey draft, blue in progress, amber waiting or sent back, green released. */
export const STATUS_TONE: Record<EvaluationStatus, BadgeTone> = { 1: 'neutral', 2: 'info', 3: 'warning', 4: 'primary', 5: 'warning', 6: 'success', 7: 'success' }

/** Self-evaluation status: 1 Pending, 2 Submitted, 3 Waived. */
export const SELF_LABEL: Record<number, string> = { 1: 'Pending', 2: 'Submitted', 3: 'Waived' }
export const SELF_TONE: Record<number, BadgeTone> = { 1: 'warning', 2: 'success', 3: 'neutral' }

/** The released states: the report is locked and can be viewed. */
export const isReleased = (status: EvaluationStatus): boolean => status === 6 || status === 7

/** The eight steps of an evaluation, in order. */
export const EVALUATION_STEPS = ['Open Cycle', 'Self-Evaluation', 'Formator Draft', 'Faculty Review', 'Admin Review And Sign', 'Seminarian Reads', 'Release', 'Sponsor Acknowledges']

/** The step the evaluation is on (zero-based; every step is done once the sponsor has acknowledged). */
export function stepOf(evaluation: { status: EvaluationStatus; selfEvaluationStatus: number; reviewClosedAt: string | null }): number {
  switch (evaluation.status) {
    case 1: return evaluation.selfEvaluationStatus === 1 ? 1 : 2
    case 3: return 2
    case 2: return evaluation.reviewClosedAt ? 4 : 3
    case 4: return 5
    case 5: return 6
    case 6: return 7
    case 7: return 8
  }
}

/** Cycle type: 1 Annual, 2 Mid-Year. */
export const CYCLE_TYPE_LABEL: Record<number, string> = { 1: 'Annual', 2: 'Mid-Year' }
export const CYCLE_TYPE_OPTIONS: FieldOption[] = [{ value: '1', label: 'Annual' }, { value: '2', label: 'Mid-Year' }]

/** Scope of a new cycle: 1 all Active, 2 a stage, 3 a year level, 4 picked seminarians. */
export const SCOPE_OPTIONS: FieldOption[] = [
  { value: '1', label: 'All Active Seminarians' },
  { value: '2', label: 'By Stage' },
  { value: '3', label: 'By Year Level' },
  { value: '4', label: 'Pick Seminarians' },
]

/** Faculty vote: 1 Advance, 2 Advance With Conditions, 3 Do Not Advance, 4 Abstain. */
export const VOTE_LABEL: Record<number, string> = { 1: 'Advance', 2: 'Advance With Conditions', 3: 'Do Not Advance', 4: 'Abstain' }
export const VOTE_OPTIONS: FieldOption[] = Object.entries(VOTE_LABEL).map(([value, label]) => ({ value, label }))

/** Admin recommendation: 1 to 6. */
export const RECOMMENDATION_LABEL: Record<number, string> = {
  1: 'Advance', 2: 'Advance With Conditions', 3: 'Repeat Or Extend', 4: 'Recommend For A Milestone', 5: 'Leave Of Absence', 6: 'Withdrawal',
}
export const RECOMMENDATION_OPTIONS: FieldOption[] = Object.entries(RECOMMENDATION_LABEL).map(([value, label]) => ({ value, label }))

/** The four dimensions (1 Human, 2 Spiritual, 3 Intellectual, 4 Pastoral). */
export const DIMENSIONS = [{ id: 1, name: 'Human' }, { id: 2, name: 'Spiritual' }, { id: 3, name: 'Intellectual' }, { id: 4, name: 'Pastoral' }] as const

/** Template kind 1 Formator Evaluation, 2 Self-Evaluation; author kind 1 Seminarian, 2 Formator. */
export const FORMATOR_KIND = 2
export const SEMINARIAN_KIND = 1
const FORMATOR_TEMPLATE = 1
const SELF_TEMPLATE = 2

/** Supervisor evaluation type: 1 Mid-Point, 2 Final. */
export const PASTORAL_TYPE_LABEL: Record<number, string> = { 1: 'Mid-Point', 2: 'Final' }

/** The criteria of one dimension in the Formator template (`self` for the self-evaluation template). */
export const criteriaOf = (detail: EvaluationDetail, dimension: number, self = false): Criterion[] =>
  detail.criteria.filter((criterion) => criterion.dimension === dimension && criterion.templateKind === (self ? SELF_TEMPLATE : FORMATOR_TEMPLATE))

/** The saved answer of a criterion by one author. */
export const answerOf = (detail: EvaluationDetail, criterionId: number, authorKind: number): AnswerEntry | undefined =>
  detail.answers.find((answer) => answer.criterionId === criterionId && answer.authorKind === authorKind)

/** The narratives of a dimension by one author. */
export const narrativeOf = (detail: EvaluationDetail, dimension: number, authorKind: number) =>
  detail.dimensions.find((entry) => entry.dimension === dimension && entry.authorKind === authorKind)

/** The credits earned: philosophy (CreditCategory 1), undergraduate theology (2) and the total. */
export const creditsOf = (courses: readonly CompletedCourse[]) => ({
  philosophy: courses.filter((course) => course.creditCategory === 1).reduce((sum, course) => sum + course.creditsEarned, 0),
  theology: courses.filter((course) => course.creditCategory === 2).reduce((sum, course) => sum + course.creditsEarned, 0),
  total: courses.reduce((sum, course) => sum + course.creditsEarned, 0),
})

/** The rating choices of the seminary's rating scale (the value is the rating id as text). */
export const ratingOptions = (lookups: EvaluationLookups | undefined): FieldOption[] => (lookups?.ratingScale ?? []).map((rating) => ({ value: idToText(rating.id), label: rating.name }))

/** The query of the list from the table state and the status of the tab. */
export const toEvaluationQuery = (state: TableState, status: EvaluationStatus | undefined): EvaluationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  status,
})

/** A new cycle starts on the current academic year, the only active Formator template, and every Active seminarian. */
export const emptyOpenCycleValues = (lookups: EvaluationLookups | undefined): OpenCycleValues => {
  const formator = lookups?.templates.filter((template) => template.templateKind === FORMATOR_TEMPLATE) ?? []
  const self = lookups?.templates.filter((template) => template.templateKind === SELF_TEMPLATE) ?? []
  return {
    name: '', academicYearId: idToText(lookups?.academicYears.find((year) => year.isCurrent)?.id), cycleType: '1', templateId: formator.length === 1 ? idToText(formator[0]?.id) : '',
    selfTemplateId: self.length === 1 ? idToText(self[0]?.id) : '', selfDue: '', draftDue: '', reviewClose: '', scope: '1', stageId: '', yearLevelId: '', seminarianIds: [],
  }
}

/** The template choices of one kind (`self` for the self-evaluation templates). */
export const templateOptions = (lookups: EvaluationLookups | undefined, self: boolean): FieldOption[] =>
  (lookups?.templates ?? []).filter((template) => template.templateKind === (self ? SELF_TEMPLATE : FORMATOR_TEMPLATE)).map((template) => ({ value: idToText(template.id), label: template.name }))

export const toOpenCycleInput = (values: OpenCycleValues): OpenCycleInput => {
  const scope = toPositiveInt(values.scope) ?? 1
  return {
    name: values.name.trim(), academicYearId: toPositiveInt(values.academicYearId) ?? 0, cycleType: toPositiveInt(values.cycleType) ?? 1, templateId: toPositiveInt(values.templateId) ?? 0,
    selfTemplateId: toPositiveInt(values.selfTemplateId), selfEvaluationDue: emptyToUndefined(values.selfDue), draftDue: emptyToUndefined(values.draftDue),
    facultyReviewDue: emptyToUndefined(values.reviewClose), scope,
    stageId: scope === 2 ? toPositiveInt(values.stageId) : undefined,
    yearLevelId: scope === 3 ? toPositiveInt(values.yearLevelId) : undefined,
    seminarianIds: scope === 4 ? values.seminarianIds.map((id) => toPositiveInt(id)).filter((id): id is number => id !== undefined) : [],
  }
}

/** The draft as the form holds it: every dimension and Formator criterion of the cycle's template, with the saved ratings, answers and narratives. */
export function toDraftValues(detail: EvaluationDetail | undefined): DraftValues {
  if (!detail) return { dimensions: [], goals: '' }
  return {
    dimensions: DIMENSIONS.map((dimension) => {
      const saved = narrativeOf(detail, dimension.id, FORMATOR_KIND)
      return {
        dimension: dimension.id,
        ratings: criteriaOf(detail, dimension.id).map((criterion) => {
          const answer = answerOf(detail, criterion.id, FORMATOR_KIND)
          return { criterionId: criterion.id, rating: idToText(answer?.ratingId), answerText: answer?.answerText ?? '' }
        }),
        strengths: saved?.strengths ?? '',
        growth: saved?.growthAreas ?? '',
      }
    }),
    goals: detail.evaluation.developmentGoals ?? '',
  }
}

export const toDraftInput = (id: number, values: DraftValues): DraftInput => ({
  id,
  dimensions: values.dimensions.map((dimension) => ({ dimension: dimension.dimension, strengths: emptyToUndefined(dimension.strengths.trim()), growthAreas: emptyToUndefined(dimension.growth.trim()) })),
  answers: values.dimensions.flatMap((dimension) => dimension.ratings.flatMap((item) => {
    const ratingId = toPositiveInt(item.rating)
    const answerText = emptyToUndefined(item.answerText.trim())
    return ratingId === undefined && answerText === undefined ? [] : [{ criterionId: item.criterionId, ratingId, answerText }]
  })),
  goals: emptyToUndefined(values.goals.trim()),
})

/** The Release preview: the Admin signature, the seminarian's reading or refusal and a signed consent form (ConsentStatus 1). The API decides. */
export const releaseChecklist = (detail: EvaluationDetail): { label: string; ok: boolean }[] => [
  { label: 'Admin Signature', ok: Boolean(detail.evaluation.adminSignedAt) },
  { label: 'Seminarian Read Or Refusal Recorded', ok: Boolean(detail.evaluation.seminarianReadAt) || detail.evaluation.seminarianRefused },
  { label: 'Consent Form Signed', ok: detail.evaluation.consentStatus === 1 },
]

/** "Version 2" text. */
export const versionText = (version: number): string => `Version ${intToText(version)}`
