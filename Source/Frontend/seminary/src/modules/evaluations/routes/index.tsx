import type { RouteObject } from 'react-router-dom'

/** Evaluations: the list, Open Cycle, one evaluation (the id in `location.state`) and the on-screen report of a released evaluation (View Report). */
export const evaluationsRoutes: RouteObject[] = [
  { path: 'evaluations', lazy: async () => ({ Component: (await import('../pages/EvaluationsListPage')).default }) },
  { path: 'open-cycle', lazy: async () => ({ Component: (await import('../pages/OpenCyclePage')).default }) },
  { path: 'evaluation-details', lazy: async () => ({ Component: (await import('../pages/EvaluationDetailPage')).default }) },
  { path: 'evaluation-report', lazy: async () => ({ Component: (await import('../pages/EvaluationReportPage')).default }) },
]
