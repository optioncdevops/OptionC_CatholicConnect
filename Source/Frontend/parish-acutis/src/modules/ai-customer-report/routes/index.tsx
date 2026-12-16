import type { RouteObject } from 'react-router-dom'

/** The AI Customer Report screen (menu "AI Customer Report" of the AI Integration group): one page, every diocese and parish customer with its AI state, users and tokens. */
export const aiCustomerReportRoutes: RouteObject[] = [
  { path: 'ai-customer-report', lazy: async () => ({ Component: (await import('../pages/AICustomerReportPage')).default }) },
]
