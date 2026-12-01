import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import type { StepTrackItem } from '@app/components/workspace'
import { PPF_STAGES, TODAY } from '@prototype'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ConsentStatus, MyEvaluationLabel, MyFormation, MySelfEvaluation, MySelfEvaluationInput, PetitionStatus, SelfEvaluationValues, WeeklyLog, WeeklyLogValues, CompletedCourse,
} from '../types/MyPortal.types'

/** The prototype's "today" (planned dates, the consent date). */
export const MY_PORTAL_TODAY = TODAY

export const MY_PORTAL_PATHS = {
  home: '/my-home', formation: '/my-formation', evaluations: '/my-evaluations', self: '/my-self-evaluation', report: '/my-evaluation-report', academics: '/my-academics',
} as const

/** Grey due, blue with the team, amber waiting for him, green done (the colours of every module). */
export const LABEL_TONE: Record<MyEvaluationLabel, BadgeTone> = {
  'Self-Evaluation Due': 'warning', 'With Formation Team': 'info', 'Ready To Read': 'warning', Read: 'primary', Released: 'success',
}

export const PETITION_TONE: Record<PetitionStatus, BadgeTone> = {
  Petitioned: 'neutral', Voting: 'info', 'Sent To Sponsor': 'warning', Called: 'success', Deferred: 'warning', 'Not Called': 'danger', Received: 'success',
}

export const CONSENT_TONE: Record<ConsentStatus, BadgeTone> = { Signed: 'success', 'Not Signed': 'warning', Revoked: 'danger' }

export const RATING_OPTIONS: FieldOption[] = ['1', '2', '3', '4', '5'].map((value) => ({ value, label: value }))

/** The four PPF stages as a track: the stages before his current one done, the current one next (a minor seminarian is on the pathway, before them). */
export function stageSteps(formation: MyFormation): StepTrackItem[] {
  const current = PPF_STAGES.indexOf(formation.stage)
  return PPF_STAGES.map((stage, index) => ({ key: stage, label: stage, state: current < 0 ? 'todo' : index < current ? 'done' : index === current ? 'next' : 'todo' }))
}

/** The congregation's path of a religious seminarian as a track (read only). */
export function religiousSteps(formation: MyFormation): StepTrackItem[] {
  const path = formation.religiousPath ?? []
  const current = path.findIndex((step) => (formation.religiousStage ?? '').startsWith(step))
  return path.map((step, index) => ({ key: step, label: step, state: index < current ? 'done' : index === current ? 'next' : 'todo' }))
}

export const EMPTY_LOG_VALUES: WeeklyLogValues = { week: undefined, dates: '', hours: undefined, activities: '', reflection: '' }

/** The week after the last one he logged. */
export const nextWeek = (logs: readonly WeeklyLog[]): number => logs.reduce((max, log) => Math.max(max, log.week), 0) + 1

export const toSelfValues = (self: MySelfEvaluation | undefined): SelfEvaluationValues => ({
  dimensions: (self?.dimensions ?? []).map((dimension) => ({ name: dimension.name, rating: dimension.rating ? String(dimension.rating) : '', narrative: dimension.narrative })),
  goalsReview: self?.goalsReview ?? '',
})

export const toSelfInput = (values: SelfEvaluationValues): MySelfEvaluationInput => ({
  dimensions: values.dimensions.map((dimension) => ({ name: dimension.name, rating: toPositiveInt(dimension.rating) ?? null, narrative: dimension.narrative.trim() })),
  goalsReview: values.goalsReview.trim(),
})

/** Completed courses grouped by academic year and term, in order. */
export function groupBySemester(courses: readonly CompletedCourse[]): { key: string; label: string; courses: CompletedCourse[]; credits: number }[] {
  const groups: { key: string; label: string; courses: CompletedCourse[]; credits: number }[] = []
  for (const course of courses) {
    const key = String(course.semesterId)
    let group = groups.find((item) => item.key === key)
    if (!group) {
      group = { key, label: `${course.term} ${course.year}`, courses: [], credits: 0 }
      groups.push(group)
    }
    group.courses.push(course)
    group.credits += course.credits
  }
  return groups
}
