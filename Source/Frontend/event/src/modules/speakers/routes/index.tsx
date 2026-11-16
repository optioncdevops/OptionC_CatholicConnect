import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/SpeakerFormPage')).default })

/**
 * The Speakers screens (feature 8, menu path `/speakers`): the list of one event (`/speakers?eventId=12`, or the event picker), the add
 * (`/add-speaker`) and the edit or view (`/edit-speaker`); the event and the speaker id travel in the router state (rule F-22).
 */
export const speakerRoutes: RouteObject[] = [
  { path: 'speakers', lazy: async () => ({ Component: (await import('../pages/SpeakerListPage')).default }) },
  { path: 'add-speaker', lazy: formPage },
  { path: 'edit-speaker', lazy: formPage },
]
