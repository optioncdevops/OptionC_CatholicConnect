import type { RouteObject } from 'react-router-dom'

const listPage = async () => ({ Component: (await import('../pages/PhotoLiveStreamPage')).default })

/**
 * The Photos And Live Streaming screen (feature 10, menu path `/photo-gallery`): the photos of one event and, for an online event, its live streams on one page
 * (`/photo-gallery?eventId=12`, or the event picker; `/live-streaming` opens the same page, the Photo Gallery right governs both sections; Live Streaming has no menu entry since script 671 (former 656)).
 */
export const photoGalleryRoutes: RouteObject[] = [
  { path: 'photo-gallery', lazy: listPage },
  { path: 'live-streaming', lazy: listPage },
]
