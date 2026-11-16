import type { RouteObject } from 'react-router-dom'

/** The Photo Gallery screen (feature 10, menu path `/photo-gallery`): the photos of one event (`/photo-gallery?eventId=12`, or the event picker). */
export const photoGalleryRoutes: RouteObject[] = [
  { path: 'photo-gallery', lazy: async () => ({ Component: (await import('../pages/PhotoGalleryPage')).default }) },
]
