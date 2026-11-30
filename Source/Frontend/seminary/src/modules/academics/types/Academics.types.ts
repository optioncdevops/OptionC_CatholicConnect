export type { Semester, SemesterStatus, Term } from '@prototype'
export type {
  AcademicsLookups, AcademicsOption, CourseDetail, CourseInput, CourseRow, GradeInput, GradeRow, LockPreview, SemesterInput, Transcript, TranscriptGroup, TranscriptRow,
} from '@prototype/api/academicsApi'

export type AcademicsTab = 'courses' | 'transcripts'

export interface SemesterValues {
  year: string
  term: string
  start: string
  end: string
}

export interface CourseValues {
  code: string
  title: string
  area: string
  credits?: number
  facultyId: string
  yearLevels: string[]
}

export interface EnrollValues {
  mode: string
  yearLevel: string
  seminarianIds: string[]
}

/** One line of Enter Grades as the page edits it. */
export interface GradeDraft {
  seminarianId: number
  grade: string | null
  comment: string
}
