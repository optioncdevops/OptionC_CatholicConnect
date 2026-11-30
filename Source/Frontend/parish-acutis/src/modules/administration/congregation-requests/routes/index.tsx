import type { RouteObject } from 'react-router-dom'

/** The congregation request screens (menu "Congregation Requests", feature 11): the list and the review page (the id in `location.state`). */
export const congregationRequestRoutes: RouteObject[] = [
  { path: 'congregation-requests', lazy: async () => ({ Component: (await import('../pages/CongregationRequestListPage')).default }) },
  { path: 'congregation-request', lazy: async () => ({ Component: (await import('../pages/CongregationRequestReviewPage')).default }) },
]
