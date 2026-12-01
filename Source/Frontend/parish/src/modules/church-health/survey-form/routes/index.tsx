import type { RouteObject } from 'react-router-dom'

/** The Survey Form screens (menu feature 90): the open surveys (`/survey-form`) and the form of one (`/answer-survey`). */
export const surveyFormRoutes: RouteObject[] = [
  { path: 'survey-form', lazy: async () => ({ Component: (await import('../pages/SurveyFormListPage')).default }) },
  { path: 'answer-survey', lazy: async () => ({ Component: (await import('../pages/AnswerSurveyPage')).default }) },
]
