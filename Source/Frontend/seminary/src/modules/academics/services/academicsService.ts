import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  AcademicsLookups, CourseDetail, CourseInput, CourseQuery, CourseRow, EnrollInput, GradeInput, MissingGrades, SemesterInput, Transcript, TranscriptRow,
} from '../types/Academics.types'

const route = (action: string) => apiPath('seminary', 'Academics', action)

/**
 * Academics (Seminary API, `AcademicsController`): semesters, courses, enrollment, grades, Lock Semester and transcripts. The seminary and the caller come from the
 * token; the lists are paged, sorted and searched on the server. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const academicsService = {
  /** The semesters, academic years, areas, Faculty, year levels, grade scale and seminarians, and what the caller may do. */
  lookups: async (): Promise<ApiResult<AcademicsLookups>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AcademicsLookups>>(route('GetAcademicLookups'))),

  courses: async (query: CourseQuery): Promise<ApiResult<PagedResult<CourseRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<CourseRow>>>(route('GetCourses'), { params: query })),

  course: async (id: number): Promise<ApiResult<CourseDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CourseDetail>>(route('GetCourse'), { params: { id } })),

  lockPreview: async (semesterId: number): Promise<ApiResult<MissingGrades[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MissingGrades[]>>(route('GetLockPreview'), { params: { semesterId } })),

  transcripts: async (query: PageQuery): Promise<ApiResult<PagedResult<TranscriptRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<TranscriptRow>>>(route('GetTranscripts'), { params: query })),

  transcript: async (seminarianId: number): Promise<ApiResult<Transcript>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Transcript>>(route('GetTranscript'), { params: { seminarianId } })),

  /** Sets up a semester; the answer's data is the new id. */
  addSemester: async (input: SemesterInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('AddSemester'), input)),

  /** Adds a course (no id) or changes one. */
  saveCourse: async (id: number | null, input: CourseInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(id
      ? await httpClient.put<ApiResponse<null>>(route('UpdateCourse'), { ...input, id })
      : await httpClient.post<ApiResponse<number>>(route('AddCourse'), input)),

  /** Enrolls a whole year level or the seminarians picked; the answer's data is the number enrolled. */
  enroll: async (input: EnrollInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('EnrollSeminarians'), input)),

  removeEnrollment: async (courseId: number, seminarianId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('RemoveEnrollment'), { params: { courseId, seminarianId } })),

  /** Saves the grades, or submits them (every enrolled man needs a grade). */
  saveGrades: async (courseId: number, grades: GradeInput[], submit: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveGrades'), { courseId, grades, submit })),

  lockSemester: async (semesterId: number, markIncomplete: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('LockSemester'), { semesterId, markIncomplete })),

  releaseTranscript: async (seminarianId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('ReleaseTranscript'), { seminarianId })),
}
