import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/AIFaqFormPage')).default })

/**
 * The AI FAQ screens (menu "AI FAQ", feature 26 of the AI Integration group): the list, the add and edit form (the id in `location.state`) and the Top Questions list. The router guards all four with
 * the right of the one menu page `/ai-faq`, so a person who may open the page may open its Top Questions too.
 */
export const aiFaqRoutes: RouteObject[] = [
  { path: 'ai-faq', lazy: async () => ({ Component: (await import('../pages/AIFaqListPage')).default }) },
  { path: 'add-ai-faq', lazy: form },
  { path: 'edit-ai-faq', lazy: form },
  { path: 'ai-questions', lazy: async () => ({ Component: (await import('../pages/AIQuestionListPage')).default }) },
]
