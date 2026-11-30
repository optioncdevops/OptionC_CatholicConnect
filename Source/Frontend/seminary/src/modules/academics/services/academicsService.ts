import { academicsApi, type CourseInput, type GradeInput, type SemesterInput } from '@prototype/api/academicsApi'

/** Academics: semesters, courses and grades, Lock Semester and transcripts. Answers from the prototype layer until the Seminary API exists. */
export const academicsService = {
  semesters: () => academicsApi.semesters(),
  lookups: () => academicsApi.lookups(),
  courses: (semesterId: number) => academicsApi.courses(semesterId),
  setUpSemester: (input: SemesterInput) => academicsApi.setUpSemester(input),
  saveCourse: (id: number | null, input: CourseInput) => academicsApi.saveCourse(id, input),
  enroll: (courseId: number, yearLevel: string | null, seminarianIds: number[]) => academicsApi.enroll(courseId, yearLevel, seminarianIds),
  unenroll: (courseId: number, seminarianId: number) => academicsApi.unenroll(courseId, seminarianId),
  course: (id: number) => academicsApi.course(id),
  saveGrades: (id: number, rows: GradeInput[], submit: boolean) => academicsApi.saveGrades(id, rows, submit),
  lockPreview: (semesterId: number) => academicsApi.lockPreview(semesterId),
  lockSemester: (semesterId: number, markIncomplete: boolean) => academicsApi.lockSemester(semesterId, markIncomplete),
  transcripts: () => academicsApi.transcripts(),
  transcript: (seminarianId: number) => academicsApi.transcript(seminarianId),
  releaseTranscript: (seminarianId: number) => academicsApi.releaseTranscript(seminarianId),
}
