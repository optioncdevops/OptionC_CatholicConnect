import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SponsorFormPage')).default })

/**
 * The Sponsors screens (feature 9, menu path `/sponsors`): the list of one event (`/sponsors?eventId=12`, or the event picker), the add
 * (`/add-sponsor`) and the edit or view (`/edit-sponsor`); the event and the sponsor id travel in the router state (rule F-22).
 */
export const sponsorRoutes: RouteObject[] = [
  { path: 'sponsors', lazy: async () => ({ Component: (await import('../pages/SponsorListPage')).default }) },
  { path: 'add-sponsor', lazy: formPage },
  { path: 'edit-sponsor', lazy: formPage },
]
