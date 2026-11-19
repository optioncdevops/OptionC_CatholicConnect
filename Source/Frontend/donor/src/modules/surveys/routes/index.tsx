import type { RouteObject } from 'react-router-dom'

/**
 * The survey screens (inside the layout): `/surveys` by role (Admin Survey Details, menu 212, or the donor's answered surveys, menu 308), the
 * editor (`/survey-editor`, Admin, the survey in `location.state`), the default survey (`/default-survey`, SuperAdmin, menu 106), the answer page
 * (`/survey-response`, Donor, the survey and event in `location.state`), Survey Settings (`/survey-settings`, Admin, menu 224), Survey Answered
 * Details (`/survey-answers`, Admin and SuperAdmin, reached by View, the survey and event in `location.state`) and the reports (`/survey-report`,
 * Admin, menu 222; `/default-survey-report`, SuperAdmin, menu 108; one page, titled by its path).
 */
export const surveyRoutes: RouteObject[] = [
  { path: 'surveys', lazy: async () => ({ Component: (await import('../pages/SurveysByRolePage')).default }) },
  { path: 'survey-editor', lazy: async () => ({ Component: (await import('../pages/SurveyEditorPage')).default }) },
  { path: 'default-survey', lazy: async () => ({ Component: (await import('../pages/SurveyEditorPage')).default }) },
  { path: 'survey-response', lazy: async () => ({ Component: (await import('../pages/SurveyResponsePage')).default }) },
  { path: 'survey-settings', lazy: async () => ({ Component: (await import('../pages/SurveySettingsPage')).default }) },
  { path: 'survey-answers', lazy: async () => ({ Component: (await import('../pages/SurveyAnswersPage')).default }) },
  { path: 'survey-report', lazy: async () => ({ Component: (await import('../pages/SurveyReportPage')).default }) },
  { path: 'default-survey-report', lazy: async () => ({ Component: (await import('../pages/SurveyReportPage')).default }) },
]

/** The survey link landing (outside the signed-in layout, like the sign-in page): `/survey/{token}`. */
export const surveyPublicRoutes: RouteObject[] = [
  { path: '/survey/:token', lazy: async () => ({ Component: (await import('../pages/SurveyLinkPage')).default }) },
]
