import type { RouteObject } from 'react-router-dom'

/** Academics: Courses And Grades (and Transcripts), Enter Grades and Enroll Seminarians (the course id in `location.state`), the printable transcript (the seminarian id in `state`). */
export const academicsRoutes: RouteObject[] = [
  { path: 'academics', lazy: async () => ({ Component: (await import('../pages/AcademicsPage')).default }) },
  { path: 'course-grades', lazy: async () => ({ Component: (await import('../pages/CourseGradesPage')).default }) },
  { path: 'course-enroll', lazy: async () => ({ Component: (await import('../pages/CourseEnrollPage')).default }) },
  { path: 'transcript-report', lazy: async () => ({ Component: (await import('../pages/TranscriptReportPage')).default }) },
]
