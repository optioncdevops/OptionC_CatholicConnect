export type {
  AcceptInput, ActivityEntry, AdmissionLookups, ApplicationDetail, ApplicationInput, ApplicationRow, ApplicationStatus, ChecklistChange, ChecklistItem, ChecklistStatus, DuplicateMatch,
  FormationPath, FormationStage,
} from '@prototype'

/** The tab of the Admissions list: every application, or one status. */
export type AdmissionsTab = 'All' | 'New' | 'Missing Items' | 'Ready' | 'Accepted' | 'Returned'

export interface EducationValues {
  school: string
  program: string
  years: string
}

/** Add Application (a paper application). */
export interface ApplicationFormValues {
  firstName: string
  lastName: string
  dateOfBirth: string
  email: string
  phone: string
  address: string
  city: string
  state: string
  parish: string
  guardianName: string
  guardianEmail: string
  guardianPhone: string
  sponsorId: string
  sponsorContact: string
  path: string
  startYear: string
  education: EducationValues[]
  priorFormation: string
  startingStageOther: boolean
  startingStageReason: string
}

export interface AcceptValues {
  startDate: string
  stage: string
  yearLevel: string
  formatorId: string
}

export interface ReasonValues {
  reason: string
}

export interface FileValues {
  fileName: string
}
