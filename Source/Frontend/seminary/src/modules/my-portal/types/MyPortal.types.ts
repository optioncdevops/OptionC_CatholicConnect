export type {
  MyAcademics, MyCurrentCourse, MyDate, MyEvaluationLabel, MyEvaluationRow, MyFormation, MyHome, MyPetition, MyPetitionInput, MyPlacement, MyReport, MyReportDimension,
  MySelfDimension, MySelfEvaluation, MySelfEvaluationInput, MySignInput, MyTask, MyWeeklyLogInput,
} from '@prototype/api/myApi'
export type { CompletedCourse, PrerequisiteStatus } from '@prototype/derive'
export type { ConsentStatus, MilestoneName, NotificationEntry, PetitionStatus, StageHistoryEntry, WeeklyLog } from '@prototype'

export interface WeeklyLogValues {
  week?: number
  dates: string
  hours?: number
  activities: string
  reflection: string
}

export interface PetitionValues {
  plannedDate: string
  letter: string
}

export interface ConsentValues {
  agree: boolean
  typedName: string
  signedOn: string
}

export interface SelfDimensionValues {
  name: string
  rating: string
  narrative: string
}

export interface SelfEvaluationValues {
  dimensions: SelfDimensionValues[]
  goalsReview: string
}

export interface SignValues {
  response: string
}
