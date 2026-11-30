import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { TODAY } from '@prototype'
import type {
  ChangeStatusInput, ChangeStatusValues, CompletedCourse, ProfileTab, SeminarianFilters, SeminarianProfile, SeminarianRow, SeminarianStatus, StatusAction,
} from '../types/Seminarians.types'

export const SEMINARIANS_PATHS = { list: '/seminarians', profile: '/seminarian-profile', evaluation: '/evaluation-details', transcript: '/transcript-report' } as const

/** Status colours shared by every module: green active, amber waiting, red ended, blue in another state. */
export const STATUS_TONE: Record<SeminarianStatus, BadgeTone> = {
  Active: 'success', 'On Leave': 'warning', Withdrawn: 'danger', Dismissed: 'danger', 'Ordained/Closed': 'primary', Transitioned: 'info',
}

/** The colour of an evaluation, placement or petition status. */
export const toneOfStatus = (status: string): BadgeTone => {
  if (['Released', 'Acknowledged', 'Reviewed', 'Called', 'Received', 'Signed', 'Running'].includes(status)) return 'success'
  if (['Draft', 'Proposed', 'Petitioned', 'Not Signed', 'Not Opened'].includes(status)) return 'neutral'
  if (['Sent Back', 'Deferred', 'Admin Signed', 'Sent To Sponsor', 'Sponsor Approved'].includes(status)) return 'warning'
  if (['Not Called', 'Revoked'].includes(status)) return 'danger'
  return 'info'
}

export const EMPTY_FILTERS: SeminarianFilters = { stage: null, yearLevel: null, sponsor: null, formator: null, status: null }

export const filterSeminarians = (rows: readonly SeminarianRow[], filters: SeminarianFilters): SeminarianRow[] =>
  rows.filter((row) => (!filters.stage || row.stage === filters.stage) && (!filters.yearLevel || row.yearLevel === filters.yearLevel) && (!filters.sponsor || row.sponsor === filters.sponsor)
    && (!filters.formator || String(row.formatorId) === filters.formator) && (!filters.status || row.status === filters.status))

/** The tabs a profile shows: the Faculty summary has Personal, Formation and Academics only. */
export function tabsOf(profile: SeminarianProfile): { key: ProfileTab; label: string }[] {
  const all: { key: ProfileTab; label: string }[] = [
    { key: 'personal', label: 'Personal' }, { key: 'sponsor', label: 'Sponsor' }, { key: 'formation', label: 'Formation' }, { key: 'evaluations', label: 'Evaluations' },
    { key: 'academics', label: 'Academics' }, { key: 'internships', label: 'Internships' }, { key: 'milestones', label: 'Milestones' }, { key: 'documents', label: 'Documents' }, { key: 'history', label: 'History' },
  ]
  return profile.scope === 'summary' ? all.filter((tab) => ['personal', 'formation', 'academics'].includes(tab.key)) : all
}

/** Completed courses grouped by academic year and term, in order. */
export function groupCourses(courses: readonly CompletedCourse[]): { key: string; label: string; courses: CompletedCourse[]; credits: number }[] {
  const groups = new Map<string, CompletedCourse[]>()
  courses.forEach((course) => {
    const key = `${course.year} · ${course.term}`
    groups.set(key, [...(groups.get(key) ?? []), course])
  })
  return [...groups.entries()].map(([key, list]) => ({ key, label: key, courses: list, credits: list.reduce((sum, course) => sum + course.credits, 0) }))
}

export const PATH_OPTIONS: FieldOption[] = ['College', 'Pre-Theology'].map((path) => ({ value: path, label: path }))

export const actionOptions = (actions: readonly StatusAction[]): FieldOption[] => actions.map((action) => ({ value: action, label: action }))

/** The reason categories of Settings used for a change. */
export const reasonOptions = (reasons: readonly { name: string; appliesTo: string[] }[], action: string): FieldOption[] =>
  reasons.filter((reason) => reason.appliesTo.includes(action)).map((reason) => ({ value: reason.name, label: reason.name }))

export const emptyChangeStatus = (action: string, seminaryName: string): ChangeStatusValues => ({
  action, effectiveDate: TODAY, reasonCategory: '', summary: '', expectedReturn: '', fromSeminary: seminaryName, toSeminary: '', completed: true, recommendation: '', newPath: '',
  notContinuing: false, notContinuingReason: '',
})

export const toChangeStatusInput = (values: ChangeStatusValues): ChangeStatusInput => ({
  ...values, action: values.action as StatusAction, summary: values.summary.trim(), recommendation: values.recommendation.trim(), notContinuingReason: values.notContinuingReason.trim(),
})
