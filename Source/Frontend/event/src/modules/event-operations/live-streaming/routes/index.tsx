import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/LiveStreamFormPage')).default })

/**
 * The Live Streaming screens (no right of its own: the Photo Gallery right, feature 10, governs them; script 671 (former 656)): the add (`/add-live-stream`) and the edit or view (`/edit-live-stream`); the event and the live stream id
 * travel in the router state (rule F-22). The list of the live streams is the Live Streaming section of the Photos And Live Streaming page (`/live-streaming` is a route of the
 * Photo Gallery module, `LiveStreamsPanel`).
 */
export const liveStreamRoutes: RouteObject[] = [
  { path: 'add-live-stream', lazy: formPage },
  { path: 'edit-live-stream', lazy: formPage },
]
