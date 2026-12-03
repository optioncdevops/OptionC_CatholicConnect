import type { RouteObject } from 'react-router-dom'

export const forgotPasswordRoute: RouteObject = {
  path: '/forgot-password',
  lazy: async () => ({ Component: (await import('./pages/ForgotPasswordPage')).default }),
}

export const loginRoute: RouteObject = {
  path: '/login',
  lazy: async () => ({ Component: (await import('./pages/LoginPage')).default }),
}
