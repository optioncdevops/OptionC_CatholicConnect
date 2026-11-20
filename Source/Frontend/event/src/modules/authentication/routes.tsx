import type { RouteObject } from 'react-router-dom'

export const loginRoute: RouteObject = {
  path: '/login',
  lazy: async () => ({ Component: (await import('./pages/LoginPage')).default }),
}

/** Where CFR sends a person who opened the app from the app hub: `/sso/authorization?code=...`. */
export const launchRoute: RouteObject = {
  path: '/sso/authorization',
  lazy: async () => ({ Component: (await import('./pages/LaunchPage')).default }),
}
