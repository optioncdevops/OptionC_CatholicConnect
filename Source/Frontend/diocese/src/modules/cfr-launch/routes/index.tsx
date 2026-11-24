import type { RouteObject } from 'react-router-dom'

/** The public landing page of a launch from the CFR app hub (outside the signed-in layout, like the sign-in page): CFR opens `/sso/authorization?code=...`. */
export const cfrLaunchRoutes: RouteObject[] = [
  { path: '/sso/authorization', lazy: async () => ({ Component: (await import('../pages/CfrLaunchPage')).default }) },
]
