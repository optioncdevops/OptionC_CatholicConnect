import type { RouteObject } from 'react-router-dom'

/**
 * The Registration Form screen (feature 5, menu path `/registration-form`): the registration form and the registration settings of one event as
 * two tabs (`/registration-form?eventId=12`, or the event picker).
 */
export const registrationFormRoutes: RouteObject[] = [
  { path: 'registration-form', lazy: async () => ({ Component: (await import('../pages/RegistrationFormPage')).default }) },
]
