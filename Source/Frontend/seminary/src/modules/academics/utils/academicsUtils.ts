import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { CourseInput, CourseRow, CourseValues, GradeDraft, GradeInput, GradeOption, GradeRow, Semester, SemesterInput, SemesterValues } from '../types/Academics.types'

export const ACADEMICS_PATHS = { list: '/academics', grades: '/course-grades', enroll: '/course-enroll', transcript: '/transcript-report' } as const

/** The semester codes of the API (`Semester.Term`, `Semester.Status`, `Course.GradingMode`, `CourseEnrollment.PassFail` / `SpecialGrade`). */
const TERM_LABEL: Record<number, string> = { 1: 'Fall', 2: 'January Term', 3: 'Spring', 4: 'Summer' }
const SEMESTER_STATUS_LABEL: Record<number, string> = { 1: 'Open', 2: 'Grading', 3: 'Locked' }
export const SEMESTER_LOCKED = 3
const GRADING_PASS_FAIL = 2
const PASS_FAIL_LABEL: Record<number, string> = { 1: 'Pass', 2: 'Fail' }
const SPECIAL_GRADE_LABEL: Record<number, string> = { 1: 'Incomplete', 2: 'Withdrawn' }

/** The seminarian status codes of the API. */
const SEMINARIAN_STATUS_LABEL: Record<number, string> = { 1: 'Active', 2: 'On Leave', 3: 'Withdrawn', 4: 'Dismissed', 5: 'Ordained Deacon', 6: 'Ordained Priest', 7: 'Closed' }

export const termLabel = (term: number): string => TERM_LABEL[term] ?? ''
export const semesterStatusLabel = (status: number): string => SEMESTER_STATUS_LABEL[status] ?? ''
export const seminarianStatusLabel = (status: number): string => SEMINARIAN_STATUS_LABEL[status] ?? ''

export const TERM_OPTIONS: FieldOption[] = Object.entries(TERM_LABEL).map(([value, label]) => ({ value, label }))

/** Status colours shared by the app: blue in progress, amber waiting, green done. */
export const semesterTone = (status: number): BadgeTone => (status === SEMESTER_LOCKED ? 'success' : status === 2 ? 'warning' : 'info')

export const ENROLL_MODE_OPTIONS: FieldOption[] = [
  { value: 'yearLevel', label: 'By Year Level', description: 'Everyone in formation in that year level (for example All Theology I).' },
  { value: 'pick', label: 'One By One', description: 'Pick the seminarians.' },
]

export const semesterLabel = (semester: { term: number; academicYear: string }): string => `${termLabel(semester.term)} ${semester.academicYear}`

/** A credit-hour number as text (credit hours may have one decimal). */
export const creditsText = (value: number | null | undefined): string => (typeof value === 'number' ? String(value) : '')

/** The academic years that have semesters, newest first (the API answers them newest first). */
export const yearOptions = (semesters: readonly Semester[]): FieldOption[] =>
  [...new Map(semesters.map((semester) => [semester.academicYearId, semester.academicYear])).entries()].map(([value, label]) => ({ value: String(value), label }))

/** The semester shown first: the one being graded, else the first open one, else the latest. */
export const defaultSemester = (semesters: readonly Semester[]): Semester | undefined =>
  semesters.find((semester) => semester.status === 2) ?? semesters.find((semester) => semester.status === 1) ?? semesters.at(0)

/** The table state as the API's page query. */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search), sortBy: state.sorting[0]?.id, sortDescending: state.sorting[0]?.desc,
})

export const EMPTY_SEMESTER_VALUES: SemesterValues = { academicYearId: '', term: '', start: '', end: '' }
export const toSemesterInput = (values: SemesterValues): SemesterInput => ({
  academicYearId: toPositiveInt(values.academicYearId) ?? 0, term: toPositiveInt(values.term) ?? 0, startDate: emptyToUndefined(values.start) ?? null, endDate: emptyToUndefined(values.end) ?? null,
})

export const toCourseValues = (course: CourseRow | null): CourseValues => (course ? {
  code: course.courseCode, title: course.title, areaId: String(course.areaId), credits: course.creditHours, facultyId: course.facultyStaffId ? String(course.facultyStaffId) : '',
} : { code: '', title: '', areaId: '', credits: undefined, facultyId: '' })

/** The course form as the API's input; the grading mode of an edited course is kept (a new course is graded on the scale). */
export const toCourseInput = (values: CourseValues, semesterId: number, course: CourseRow | null): CourseInput => ({
  semesterId, courseCode: values.code.trim().toUpperCase(), title: values.title.trim(), areaId: toPositiveInt(values.areaId) ?? 0, creditHours: values.credits ?? 0,
  gradingMode: course?.gradingMode ?? 1, facultyStaffId: toPositiveInt(values.facultyId) ?? null,
})

/** The grade choices of a course: its scale's grades (or Pass and Fail), then Incomplete and Withdrawn. */
export const gradeOptions = (gradingMode: number, grades: readonly GradeOption[]): FieldOption[] => [
  ...(gradingMode === GRADING_PASS_FAIL
    ? Object.entries(PASS_FAIL_LABEL).map(([value, label]) => ({ value: `p:${value}`, label }))
    : grades.map((grade) => ({ value: `g:${String(grade.id)}`, label: grade.name, description: grade.description ?? undefined }))),
  ...Object.entries(SPECIAL_GRADE_LABEL).map(([value, label]) => ({ value: `s:${value}`, label })),
]

/** The grade of a line as text: the scale grade, Pass/Fail or Incomplete/Withdrawn. */
export const gradeText = (row: { grade: string | null; passFail: number | null; specialGrade: number | null }): string =>
  row.grade ?? (row.passFail ? PASS_FAIL_LABEL[row.passFail] : undefined) ?? (row.specialGrade ? SPECIAL_GRADE_LABEL[row.specialGrade] : undefined) ?? ''

const gradeCode = (row: GradeRow): string | null =>
  (row.gradeScaleId ? `g:${String(row.gradeScaleId)}` : row.passFail ? `p:${String(row.passFail)}` : row.specialGrade ? `s:${String(row.specialGrade)}` : null)

export const toGradeDrafts = (rows: readonly GradeRow[]): GradeDraft[] => rows.map((row) => ({ seminarianId: row.seminarianId, grade: gradeCode(row), comment: row.comment ?? '' }))

export const toGradeInput = (draft: GradeDraft): GradeInput => {
  const [kind, id] = (draft.grade ?? '').split(':')
  const value = toPositiveInt(id) ?? null
  return {
    seminarianId: draft.seminarianId, gradeScaleId: kind === 'g' ? value : null, passFail: kind === 'p' ? value : null, specialGrade: kind === 's' ? value : null,
    comment: emptyToUndefined(draft.comment) ?? null,
  }
}
