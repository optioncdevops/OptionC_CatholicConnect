import type { RouteObject } from 'react-router-dom'

/**
 * The participant survey screens of the portal, behind the sign-in guard of the router: the surveys of one booking (`/my-surveys`) and the answer
 * form of one survey (`/answer-survey`). The booking and the survey travel in the router state (rule F-22).
 */
export const participantSurveyRoutes: RouteObject[] = [
  { path: 'my-surveys', lazy: async () => ({ Component: (await import('../pages/MySurveysPage')).default }) },
  { path: 'answer-survey', lazy: async () => ({ Component: (await import('../pages/SurveyAnswerPage')).default }) },
]
