import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SurveyFormPage')).default })

/** The Survey screens (menu feature 87): the list (`/surveys`), the form with its questions (`/add-survey`, `/edit-survey`) and the results (`/survey-results`). */
export const surveyRoutes: RouteObject[] = [
  { path: 'surveys', lazy: async () => ({ Component: (await import('../pages/SurveyListPage')).default }) },
  { path: 'add-survey', lazy: formPage },
  { path: 'edit-survey', lazy: formPage },
  { path: 'survey-results', lazy: async () => ({ Component: (await import('../pages/SurveyResultsPage')).default }) },
]
