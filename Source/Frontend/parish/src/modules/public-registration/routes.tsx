import type { RouteObject } from 'react-router-dom'
import { REGISTRATION_PATHS } from './utils/publicRegistrationUtils'

/**
 * The public online registration, outside the sign-in like the login page: `/register?key=` lets the visitor choose Family or Member, and each choice opens
 * its own form page (`/register-family?key=`, `/register-member?key=`; one page that reads the registration from its path).
 */
export const publicRegistrationRoutes: RouteObject[] = [
  { path: REGISTRATION_PATHS.choice, lazy: async () => ({ Component: (await import('./pages/PublicRegistrationPage')).default }) },
  { path: REGISTRATION_PATHS.family, lazy: async () => ({ Component: (await import('./pages/RegistrationFormPage')).default }) },
  { path: REGISTRATION_PATHS.member, lazy: async () => ({ Component: (await import('./pages/RegistrationFormPage')).default }) },
]
