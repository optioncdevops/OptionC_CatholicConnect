/** A year level (`YearLevelResult`), in its order, tied to its stage (Seminary.Stage id). */
export interface YearLevel {
  id: number
  name: string
  stageId: number
  sortOrder: number
  isActive: boolean
  /** True when a seminarian or a stage record refers to it: Delete is disabled. */
  isInUse: boolean
}

/** A grade of the seminary's scale (`GradeScaleResult`). */
export interface GradeScaleRow {
  id: number
  sortOrder: number
  grade: string
  description: string | null
  isPassing: boolean
  isActive: boolean
}

/** A value of a simple list (`MasterValueResult`); `masterType` 1 Course Area, 3 Status Change Reason, the other types are not edited here. */
export interface MasterValue {
  id: number
  masterType: number
  value: string
  /** Set on a value the system recognises (it cannot be deleted). */
  code: string | null
  sortOrder: number
  /** Course areas only: 1 Philosophy, 2 Undergraduate Theology. */
  creditCategory: number | null
  isRequired: boolean
  isConfidential: boolean
  hasExpiry: boolean
  /** Status change reasons only: the change types, comma separated; null = every type. */
  appliesTo: string | null
  isActive: boolean
}

/** The theology prerequisite minimums and the retention years (`SettingValuesResult`, also what `Settings/SaveSettingValues` takes). */
export interface SettingValues {
  philosophyCreditMinimum: number
  theologyCreditMinimum: number
  retentionYears: number
}

/** The answer of `Settings/GetSettings`. */
export interface SeminarySettings {
  yearLevels: YearLevel[]
  gradeScale: GradeScaleRow[]
  masterValues: MasterValue[]
  values: SettingValues
}

/** `Settings/SaveYearLevel` (`YearLevelDTO`); id 0 adds. */
export interface YearLevelInput {
  id: number
  name: string
  stageId: number
  isActive: boolean
}

/** `Settings/MoveYearLevel` (`YearLevelMoveDTO`). */
export interface YearLevelMoveInput {
  id: number
  step: -1 | 1
}

/** `Settings/SaveGrade` (`GradeScaleDTO`); id 0 adds. */
export interface GradeScaleInput {
  id: number
  grade: string
  description: string | null
  isPassing: boolean
  isActive: boolean
}

/** `Settings/SaveMasterValue` (`MasterValueDTO`); id 0 adds. */
export interface MasterValueInput {
  id: number
  masterType: number
  value: string
  creditCategory: number | null
  isRequired: boolean
  isConfidential: boolean
  hasExpiry: boolean
  appliesTo: number[]
  isActive: boolean
}

export type SettingsTab = 'yearLevels' | 'gradeScale' | 'courseAreas' | 'prerequisites' | 'reasons' | 'retention'

export interface YearLevelValues {
  name: string
  /** The stage id as text. */
  stage: string
}

export interface GradeValues {
  grade: string
  description: string
  passing: boolean
}

export interface NameValues {
  name: string
}

export interface ReasonValues {
  name: string
  /** The change type ids as text. */
  appliesTo: string[]
}

export interface PrerequisiteValues {
  philosophyCredits?: number
  theologyCredits?: number
}

export interface RetentionValues {
  retentionYears?: number
}
