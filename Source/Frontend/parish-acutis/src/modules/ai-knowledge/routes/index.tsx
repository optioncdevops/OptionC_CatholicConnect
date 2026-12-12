import type { RouteObject } from 'react-router-dom'

/** The AI Knowledge screens (menu "AI Knowledge", feature 24 of the AI Integration group): the version list, one version, one page (the ids in `location.state`) and the out of date pages. */
export const aiKnowledgeRoutes: RouteObject[] = [
  { path: 'ai-knowledge', lazy: async () => ({ Component: (await import('../pages/AIKnowledgeListPage')).default }) },
  { path: 'ai-knowledge-version', lazy: async () => ({ Component: (await import('../pages/AIKnowledgeVersionPage')).default }) },
  { path: 'ai-knowledge-page', lazy: async () => ({ Component: (await import('../pages/AIKnowledgePageDetailPage')).default }) },
  { path: 'ai-knowledge-freshness', lazy: async () => ({ Component: (await import('../pages/AIKnowledgeFreshnessPage')).default }) },
]
