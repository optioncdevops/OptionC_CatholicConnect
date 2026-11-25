import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SponsorFormPage')).default })

/**
 * The Sponsors screens (feature 9, menu path `/sponsors`): the add (`/add-sponsor`) and the edit or view (`/edit-sponsor`); the event and the sponsor id travel in the router state
 * (rule F-22). The list of the sponsors is the Sponsors section of the Speakers And Sponsors page (`/sponsors` is a route of the Speakers module, `SponsorsPanel`).
 */
export const sponsorRoutes: RouteObject[] = [
  { path: 'add-sponsor', lazy: formPage },
  { path: 'edit-sponsor', lazy: formPage },
]
