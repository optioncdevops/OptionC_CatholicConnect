import type { FieldOption } from '@app/components/formControls'
import { splitList, toPositiveInt } from '@app/utilities/valueConvert'
import type { GradeScaleInput, GradeScaleRow, GradeValues, MasterValue, MasterValueInput, ReasonValues, YearLevel, YearLevelInput, YearLevelValues } from '../types/Settings.types'

export const SETTINGS_TABS = [
  { key: 'yearLevels', label: 'Year Levels' },
  { key: 'gradeScale', label: 'Grade Scale' },
  { key: 'courseAreas', label: 'Course Areas' },
  { key: 'prerequisites', label: 'Theology Prerequisites' },
  { key: 'reasons', label: 'Reason Categories' },
  { key: 'retention', label: 'Data Retention' },
] as const

/** The master lists this page edits (Seminary.MasterValue.MasterType). */
export const MASTER_TYPE = Object.freeze({ courseArea: 1, statusChangeReason: 3 } as const)

/** The stage a year level belongs to (Seminary.Stage): the four PPF stages, or the Minor Seminary pathway. */
export const STAGE_OPTIONS: FieldOption[] = [
  { value: '1', label: 'Propaedeutic' },
  { value: '2', label: 'Discipleship' },
  { value: '3', label: 'Configuration' },
  { value: '4', label: 'Vocational Synthesis' },
  { value: '5', label: 'Minor Seminary Pathway' },
]

export const MINOR_PATHWAY_STAGE_ID = 5

export const stageLabel = (stageId: number): string => STAGE_OPTIONS.find((option) => option.value === String(stageId))?.label ?? ''

/** What a reason category is offered for (StatusChange.ChangeType); none ticked = every change. */
export const REASON_USE_OPTIONS: FieldOption[] = [
  { value: '1', label: 'Leave Of Absence' },
  { value: '2', label: 'Return From Leave' },
  { value: '3', label: 'Withdrawal' },
  { value: '4', label: 'Dismissal' },
  { value: '5', label: 'Readmission' },
]

/** The uses of a reason category as labels; empty = every change. */
export const reasonUseLabels = (appliesTo: string | null): string[] =>
  splitList(appliesTo).map((id) => REASON_USE_OPTIONS.find((option) => option.value === id)?.label ?? '').filter((label) => label !== '')

const toIds = (values: readonly string[]): number[] => values.map((value) => toPositiveInt(value)).filter((id): id is number => id !== undefined)

export const toYearLevelValues = (row: YearLevel | null): YearLevelValues => ({ name: row?.name ?? '', stage: row ? String(row.stageId) : '' })
export const toYearLevelInput = (row: YearLevel | null, values: YearLevelValues): YearLevelInput =>
  ({ id: row?.id ?? 0, name: values.name.trim(), stageId: toPositiveInt(values.stage) ?? 0, isActive: row?.isActive ?? true })

export const toGradeValues = (row: GradeScaleRow | null): GradeValues => ({ grade: row?.grade ?? '', description: row?.description ?? '', passing: row?.isPassing ?? true })
export const toGradeInput = (row: GradeScaleRow | null, values: GradeValues): GradeScaleInput =>
  ({ id: row?.id ?? 0, grade: values.grade.trim(), description: values.description.trim() || null, isPassing: values.passing, isActive: row?.isActive ?? true })

/** A master value to save: the fields this page does not show (credit category, flags, active) are sent back unchanged. */
export const toMasterValueInput = (masterType: number, row: MasterValue | null, value: string, appliesTo: number[] = toIds(splitList(row?.appliesTo))): MasterValueInput => ({
  id: row?.id ?? 0, masterType, value: value.trim(), creditCategory: row?.creditCategory ?? null, isRequired: row?.isRequired ?? false, isConfidential: row?.isConfidential ?? false,
  hasExpiry: row?.hasExpiry ?? false, appliesTo, isActive: row?.isActive ?? true,
})

export const toReasonValues = (row: MasterValue | null): ReasonValues => ({ name: row?.value ?? '', appliesTo: splitList(row?.appliesTo) })
export const toReasonInput = (row: MasterValue | null, values: ReasonValues): MasterValueInput => toMasterValueInput(MASTER_TYPE.statusChangeReason, row, values.name, toIds(values.appliesTo))
