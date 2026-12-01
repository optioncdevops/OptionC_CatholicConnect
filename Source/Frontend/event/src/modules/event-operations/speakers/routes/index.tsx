import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SpeakerFormPage')).default })
const listPage = async () => ({ Component: (await import('../pages/SpeakerSponsorPage')).default })

/**
 * The Speakers screens (feature 8, menu path `/speakers`): the Speakers And Sponsors page of one event (`/speakers?eventId=12`, or the event picker; `/sponsors` opens the
 * same page, so each role reaches it through the menu entry it holds), the add (`/add-speaker`) and the edit or view (`/edit-speaker`); the event and the speaker id travel
 * in the router state (rule F-22).
 */
export const speakerRoutes: RouteObject[] = [
  { path: 'speakers', lazy: listPage },
  { path: 'sponsors', lazy: listPage },
  { path: 'add-speaker', lazy: formPage },
  { path: 'edit-speaker', lazy: formPage },
]
