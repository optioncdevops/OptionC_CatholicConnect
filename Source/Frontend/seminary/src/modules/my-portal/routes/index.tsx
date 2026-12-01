import type { RouteObject } from 'react-router-dom'

/** The seminarian's own pages (Phase 10): My Home, My Formation, My Evaluations (with the self-evaluation and the report, id in `location.state`), My Academics. */
export const myPortalRoutes: RouteObject[] = [
  { path: 'my-home', lazy: async () => ({ Component: (await import('../pages/MyHomePage')).default }) },
  { path: 'my-formation', lazy: async () => ({ Component: (await import('../pages/MyFormationPage')).default }) },
  { path: 'my-evaluations', lazy: async () => ({ Component: (await import('../pages/MyEvaluationsPage')).default }) },
  { path: 'my-self-evaluation', lazy: async () => ({ Component: (await import('../pages/MySelfEvaluationPage')).default }) },
  { path: 'my-evaluation-report', lazy: async () => ({ Component: (await import('../pages/MyEvaluationReportPage')).default }) },
  { path: 'my-academics', lazy: async () => ({ Component: (await import('../pages/MyAcademicsPage')).default }) },
]
