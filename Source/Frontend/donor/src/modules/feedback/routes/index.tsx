import type { RouteObject } from 'react-router-dom'

/** The feedback screen (inside the layout): `/feedback` by role (the Admin list of menu 211 or Add Feedback of the donor, menu 307). */
export const feedbackRoutes: RouteObject[] = [
  { path: 'feedback', lazy: async () => ({ Component: (await import('../pages/FeedbackByRolePage')).default }) },
]
