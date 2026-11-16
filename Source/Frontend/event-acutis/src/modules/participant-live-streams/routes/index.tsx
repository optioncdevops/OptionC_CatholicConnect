import type { RouteObject } from 'react-router-dom'

/**
 * The participant live stream screen of the portal, behind the sign-in guard of the router: the live streams of the event of one booking
 * (`/my-live-streams`). The booking travels in the router state (rule F-22).
 */
export const participantLiveStreamRoutes: RouteObject[] = [
  { path: 'my-live-streams', lazy: async () => ({ Component: (await import('../pages/MyLiveStreamsPage')).default }) },
]
