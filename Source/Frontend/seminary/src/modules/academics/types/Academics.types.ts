import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A semester of the seminary (`SemesterResult`): Term 1 Fall, 2 January Term, 3 Spring, 4 Summer; Status 1 Open, 2 Grading, 3 Locked. */
export interface Semester {
  id: number
  academicYearId: number
  academicYear: string
  term: number
  startDate: string | null
  endDate: string | null
  status: number
  lockedAt: string | null
}

/** One id and name of a lookup list. */
export interface AcademicsOption {
  id: number
  name: string
}

export interface AcademicYearOption extends AcademicsOption {
  isCurrent: boolean
}

export interface GradeOption extends AcademicsOption {
  description: string | null
  isPassing: boolean
}

export interface SeminarianOption extends AcademicsOption {
  stageId: number | null
  yearLevelId: number | null
}

/** The lists of the Academics pages and what the caller may do (`AcademicsLookupsResult`). */
export interface AcademicsLookups {
  caller: { isAdmin: boolean; canAdminister: boolean }
  semesters: Semester[]
  academicYears: AcademicYearOption[]
  areas: AcademicsOption[]
  faculty: AcademicsOption[]
  yearLevels: AcademicsOption[]
  grades: GradeOption[]
  seminarians: SeminarianOption[]
}

/** The columns every course answer has (`CourseBaseResult`); GradingMode 1 Grade Scale, 2 Pass/Fail. */
interface CourseBase {
  id: number
  semesterId: number
  courseCode: string
  title: string
  areaId: number
  areaName: string
  creditHours: number
  gradingMode: number
  facultyStaffId: number | null
  facultyName: string | null
  semesterStatus: number
}

/** One row of the courses list (`CourseListResult`). */
export interface CourseRow extends CourseBase {
  enrolled: number
  gradesEntered: number
  submitted: boolean
}

/** One course on Enter Grades (`CourseResult`). */
export interface Course extends CourseBase {
  academicYear: string
  term: number
  gradesSubmittedAt: string | null
  canEdit: boolean
  canAdminister: boolean
}

/** One enrolled seminarian and his grade (`EnrollmentResult`): PassFail 1 Pass, 2 Fail; SpecialGrade 1 Incomplete, 2 Withdrawn. */
export interface GradeRow {
  seminarianId: number
  name: string
  yearLevel: string | null
  gradeScaleId: number | null
  grade: string | null
  passFail: number | null
  specialGrade: number | null
  creditsEarned: number | null
  comment: string | null
  gradedAt: string | null
}

export interface CourseDetail {
  course: Course | null
  enrollments: GradeRow[]
}

/** A course of a semester with missing grades (`MissingGradesResult`). */
export interface MissingGrades {
  id: number
  courseCode: string
  title: string
  missing: number
}

/** One row of the transcripts list (`TranscriptListResult`). */
export interface TranscriptRow {
  seminarianId: number
  name: string
  stageName: string | null
  yearLevel: string | null
  philosophyCredits: number
  theologyCredits: number
  totalCredits: number
  status: number
  prerequisitesMet: boolean
  lastReleasedAt: string | null
}

export interface TranscriptHeader {
  seminarianId: number
  name: string
  seminarianNumber: string
  dateOfBirth: string
  seminaryName: string
  sponsorName: string | null
  stageName: string | null
  yearLevel: string | null
  philosophyCredits: number
  philosophyNeeded: number
  theologyCredits: number
  theologyNeeded: number
  totalCredits: number
}

/** A course on the transcript: a locked semester's result. */
export interface TranscriptLine {
  semesterId: number
  academicYear: string
  term: number
  courseCode: string
  title: string
  areaName: string
  creditHours: number
  creditsEarned: number | null
  grade: string | null
  passFail: number | null
  specialGrade: number | null
}

export interface TranscriptRelease {
  releasedAt: string
  academicYear: string | null
  releasedBy: string | null
  note: string | null
}

export interface Transcript {
  header: TranscriptHeader | null
  lines: TranscriptLine[]
  releases: TranscriptRelease[]
}

/** One page of the courses of a semester. */
export interface CourseQuery extends PageQuery {
  semesterId: number
}

export interface SemesterInput {
  academicYearId: number
  term: number
  startDate: string | null
  endDate: string | null
}

export interface CourseInput {
  semesterId: number
  courseCode: string
  title: string
  areaId: number
  creditHours: number
  gradingMode: number
  facultyStaffId: number | null
}

export interface EnrollInput {
  courseId: number
  yearLevelId: number | null
  seminarianIds: number[]
}

export interface GradeInput {
  seminarianId: number
  gradeScaleId: number | null
  passFail: number | null
  specialGrade: number | null
  comment: string | null
}

export type AcademicsTab = 'courses' | 'transcripts'

export interface SemesterValues {
  academicYearId: string
  term: string
  start: string
  end: string
}

export interface CourseValues {
  code: string
  title: string
  areaId: string
  credits?: number
  facultyId: string
}

export interface EnrollValues {
  mode: string
  yearLevelId: string
  seminarianIds: string[]
}

/** One line of Enter Grades as the page edits it: the grade is a coded choice (`g:3` a scale grade, `p:1` Pass/Fail, `s:1` Incomplete/Withdrawn). */
export interface GradeDraft {
  seminarianId: number
  grade: string | null
  comment: string
}
