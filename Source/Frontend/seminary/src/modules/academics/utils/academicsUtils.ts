import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { TODAY } from '@prototype'
import type { CourseInput, CourseRow, CourseValues, GradeDraft, GradeRow, Semester, SemesterInput, SemesterStatus, SemesterValues, Term } from '../types/Academics.types'

export const ACADEMICS_PATHS = { list: '/academics', grades: '/course-grades', transcript: '/transcript-report' } as const

/** The prototype's "today" (the print date of a transcript). */
export const ACADEMICS_TODAY = TODAY

export const TERM_OPTIONS: FieldOption[] = (['Fall', 'January Term', 'Spring', 'Summer'] satisfies Term[]).map((term) => ({ value: term, label: term }))

/** Status colours shared by the app: blue in progress, amber waiting, green done. */
export const SEMESTER_TONE: Record<SemesterStatus, BadgeTone> = { Open: 'info', Grading: 'warning', Locked: 'success' }

export const ENROLL_MODE_OPTIONS: FieldOption[] = [
  { value: 'yearLevel', label: 'By Year Level', description: 'Everyone in formation in that year level (for example All Theology I).' },
  { value: 'pick', label: 'One By One', description: 'Pick the seminarians.' },
]

export const semesterLabel = (semester: Pick<Semester, 'term' | 'year'>): string => `${semester.term} ${semester.year}`

/** The academic years that have semesters, newest first. */
export const yearOptions = (semesters: readonly Semester[]): FieldOption[] =>
  [...new Set(semesters.map((semester) => semester.year))].sort().reverse().map((year) => ({ value: year, label: year }))

/** The semester shown first: the one being graded, else the first open one, else the latest. */
export const defaultSemester = (semesters: readonly Semester[]): Semester | undefined =>
  semesters.find((semester) => semester.status === 'Grading') ?? semesters.find((semester) => semester.status === 'Open') ?? semesters.at(-1)

export const EMPTY_SEMESTER_VALUES: SemesterValues = { year: '2026-2027', term: '', start: '', end: '' }
export const toSemesterInput = (values: SemesterValues): SemesterInput => ({ year: values.year.trim(), term: values.term as Term, start: values.start, end: values.end })

export const toCourseValues = (course: CourseRow | null): CourseValues => (course ? {
  code: course.code, title: course.title, area: course.area, credits: course.credits, facultyId: String(course.facultyId), yearLevels: course.yearLevels,
} : { code: '', title: '', area: '', credits: undefined, facultyId: '', yearLevels: [] })

export const toCourseInput = (values: CourseValues, semesterId: number, facultyId: (text: string) => number | undefined): CourseInput => ({
  semesterId, code: values.code.trim().toUpperCase(), title: values.title.trim(), area: values.area, credits: values.credits ?? 0, facultyId: facultyId(values.facultyId) ?? 0, yearLevels: values.yearLevels,
})

export const toGradeDrafts = (rows: readonly GradeRow[]): GradeDraft[] => rows.map((row) => ({ seminarianId: row.seminarianId, grade: row.grade, comment: row.comment }))
