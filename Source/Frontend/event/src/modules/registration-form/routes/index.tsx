import type { RouteObject } from 'react-router-dom'

const setupPage = async () => ({ Component: (await import('../pages/RegistrationSetupPage')).default })

/**
 * The Registration Setup screen (feature 5, menu path `/registration-form`): the registration form and settings, the tickets and the discounts of one event on one page
 * (`/registration-form?eventId=12`, or the event picker; `/tickets` and `/discounts` open the same page, so each role reaches it through the menu entry it holds).
 */
export const registrationFormRoutes: RouteObject[] = [
  { path: 'registration-form', lazy: setupPage },
  { path: 'tickets', lazy: setupPage },
  { path: 'discounts', lazy: setupPage },
]
