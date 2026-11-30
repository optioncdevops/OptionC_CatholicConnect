import type { FieldOption } from '@app/components/formControls'
import { PPF_STAGES } from '@prototype'
import type {
  FormationStage, GradeScaleRow, GradeValues, InternshipSite, ReasonCategory, ReasonValues, SiteType, SiteValues, YearLevel, YearLevelValues,
} from '../types/Settings.types'

export const SETTINGS_TABS = [
  { key: 'yearLevels', label: 'Year Levels' },
  { key: 'gradeScale', label: 'Grade Scale' },
  { key: 'courseAreas', label: 'Course Areas' },
  { key: 'prerequisites', label: 'Theology Prerequisites' },
  { key: 'template', label: 'Evaluation Form Template' },
  { key: 'sites', label: 'Internship Sites' },
  { key: 'reasons', label: 'Reason Categories' },
  { key: 'retention', label: 'Data Retention' },
] as const

/** The stage a year level belongs to: the four PPF stages, or the Minor Seminary pathway. */
export const STAGE_OPTIONS: FieldOption[] = [...PPF_STAGES, 'Minor Seminary Pathway'].map((stage) => ({ value: stage, label: stage }))

export const SITE_TYPE_OPTIONS: FieldOption[] = ['Parish', 'Hospital', 'School', 'Prison', 'Other'].map((type) => ({ value: type, label: type }))

/** What a reason category is used for (Change Status, Phase 4). */
export const REASON_USE_OPTIONS: FieldOption[] = ['Leave Of Absence', 'Withdrawal', 'Dismissal'].map((use) => ({ value: use, label: use }))

export const toYearLevelValues = (row: YearLevel | null): YearLevelValues => ({ name: row?.name ?? '', stage: row?.stage ?? '' })
export const toYearLevel = (row: YearLevel | null, values: YearLevelValues): YearLevel => ({ id: row?.id ?? 0, order: row?.order ?? 0, name: values.name.trim(), stage: values.stage as FormationStage })

export const toGradeValues = (row: GradeScaleRow | null): GradeValues => ({ grade: row?.grade ?? '', description: row?.description ?? '', passing: row?.passing ?? true })
export const toGrade = (row: GradeScaleRow | null, values: GradeValues): GradeScaleRow => ({ id: row?.id ?? 0, order: row?.order ?? 0, grade: values.grade.trim(), description: values.description.trim(), passing: values.passing })

export const toReasonValues = (row: ReasonCategory | null): ReasonValues => ({ name: row?.name ?? '', appliesTo: row?.appliesTo ?? [] })
export const toReason = (row: ReasonCategory | null, values: ReasonValues): ReasonCategory => ({ id: row?.id ?? 0, name: values.name.trim(), appliesTo: values.appliesTo })

export const toSiteValues = (row: InternshipSite | null): SiteValues => ({
  name: row?.name ?? '', type: row?.type ?? '', address: row?.address ?? '', supervisorName: row?.supervisorName ?? '', supervisorEmail: row?.supervisorEmail ?? '',
  supervisorPhone: row?.supervisorPhone ?? '', usesParishPortal: row?.usesParishPortal ?? false, approvedForSponsorIds: (row?.approvedForSponsorIds ?? []).map(String),
})
export const toSite = (row: InternshipSite | null, values: SiteValues, sponsorIds: (text: string) => number | undefined): InternshipSite => ({
  id: row?.id ?? 0, name: values.name.trim(), type: values.type as SiteType, address: values.address.trim(), supervisorName: values.supervisorName.trim(),
  supervisorEmail: values.supervisorEmail.trim(), supervisorPhone: values.supervisorPhone.trim(), usesParishPortal: values.usesParishPortal,
  approvedForSponsorIds: values.approvedForSponsorIds.map(sponsorIds).filter((id): id is number => id !== undefined),
})

/** The criteria of a dimension as the dialog holds them (one per line) and back. */
export const criteriaToText = (criteria: readonly string[]): string => criteria.join('\n')
export const textToCriteria = (text: string): string[] => text.split('\n').map((line) => line.trim()).filter((line) => line !== '')
