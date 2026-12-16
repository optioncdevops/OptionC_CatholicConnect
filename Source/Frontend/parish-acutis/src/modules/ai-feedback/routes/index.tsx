import type { RouteObject } from 'react-router-dom'

/** The AI Feedback screen (menu "AI Feedback" of the AI Integration group): one page, the ratings of the chat users and the questions the FAQ learned from them, as two tabs. */
export const aiFeedbackRoutes: RouteObject[] = [
  { path: 'ai-feedback', lazy: async () => ({ Component: (await import('../pages/AIFeedbackPage')).default }) },
]
