import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/LiveStreamFormPage')).default })

/**
 * The Live Streaming screens (feature 39, menu path `/live-streaming`): the list of one online event (`/live-streaming?eventId=12`, or the event picker),
 * the add (`/add-live-stream`) and the edit or view (`/edit-live-stream`); the event and the live stream id travel in the router state (rule F-22).
 */
export const liveStreamRoutes: RouteObject[] = [
  { path: 'live-streaming', lazy: async () => ({ Component: (await import('../pages/LiveStreamListPage')).default }) },
  { path: 'add-live-stream', lazy: formPage },
  { path: 'edit-live-stream', lazy: formPage },
]
