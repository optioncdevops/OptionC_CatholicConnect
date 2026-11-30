export type {
  EvaluationTemplate, FormationStage, GradeScaleRow, InternshipSite, NamedItem, Prerequisites, ReasonCategory, SeminarySettings, SiteType, Sponsor, YearLevel,
} from '@prototype'

export type SettingsTab = 'yearLevels' | 'gradeScale' | 'courseAreas' | 'prerequisites' | 'template' | 'sites' | 'reasons' | 'retention'

export interface YearLevelValues {
  name: string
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
  appliesTo: string[]
}

export interface SiteValues {
  name: string
  type: string
  address: string
  supervisorName: string
  supervisorEmail: string
  supervisorPhone: string
  usesParishPortal: boolean
  approvedForSponsorIds: string[]
}

export interface PrerequisiteValues {
  philosophyCredits?: number
  theologyCredits?: number
}

export interface RetentionValues {
  retentionYears?: number
}

/** The criteria of one dimension as the edit dialog holds them: one criterion per line. */
export interface CriteriaValues {
  criteria: string
}
