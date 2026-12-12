import type { RouteObject } from 'react-router-dom'

const form = async () => ({ Component: (await import('../pages/AIRuleFormPage')).default })

/** The AI rule screens (menu "AI Rules", feature 25 of the AI Integration group): the list with the rules pack preview, and the add and edit form (the id in `location.state`). */
export const aiRuleRoutes: RouteObject[] = [
  { path: 'ai-rules', lazy: async () => ({ Component: (await import('../pages/AIRuleListPage')).default }) },
  { path: 'add-ai-rule', lazy: form },
  { path: 'edit-ai-rule', lazy: form },
]
