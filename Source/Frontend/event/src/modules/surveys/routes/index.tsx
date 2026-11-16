import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SurveyFormPage')).default })

/**
 * The Surveys screens (feature 40, menu path `/surveys`): the list with its two tabs (`/surveys`), the add (`/add-survey`), the edit or view
 * (`/edit-survey`) and the results (`/survey-results`); the survey id travels in the router state (rule F-22).
 */
export const surveyRoutes: RouteObject[] = [
  { path: 'surveys', lazy: async () => ({ Component: (await import('../pages/SurveyListPage')).default }) },
  { path: 'add-survey', lazy: formPage },
  { path: 'edit-survey', lazy: formPage },
  { path: 'survey-results', lazy: async () => ({ Component: (await import('../pages/SurveyResultsPage')).default }) },
]
