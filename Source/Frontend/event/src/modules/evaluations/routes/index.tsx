import type { RouteObject } from 'react-router-dom'

/**
 * The Event Evaluations screens (feature 27, menu path `/event-evaluations`): the list of events (`/event-evaluations`), the evaluation form
 * of one event (`/evaluate-event`) and its results (`/event-evaluation-results`); the event travels in the router state (rule F-22).
 */
export const evaluationRoutes: RouteObject[] = [
  { path: 'event-evaluations', lazy: async () => ({ Component: (await import('../pages/EvaluationListPage')).default }) },
  { path: 'evaluate-event', lazy: async () => ({ Component: (await import('../pages/EvaluationFormPage')).default }) },
  { path: 'event-evaluation-results', lazy: async () => ({ Component: (await import('../pages/EvaluationResultsPage')).default }) },
]
