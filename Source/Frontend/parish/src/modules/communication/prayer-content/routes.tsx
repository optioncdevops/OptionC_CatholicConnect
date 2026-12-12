import type { RouteObject } from 'react-router-dom'

/** The Prayer Content menus of Worship & Scheduling: one page each (the daily readings and liturgical days have no screen yet). */
export const prayerContentRoutes: RouteObject[] = [
  { path: 'prayer-livestream-videos', lazy: async () => ({ Component: (await import('./pages/LivestreamVideosPage')).default }) },
  { path: 'prayer-adoration-hours', lazy: async () => ({ Component: (await import('./pages/AdorationHoursPage')).default }) },
  { path: 'prayer-novenas', lazy: async () => ({ Component: (await import('./pages/NovenasPage')).default }) },
  { path: 'prayer-reading-plans', lazy: async () => ({ Component: (await import('./pages/ReadingPlansPage')).default }) },
  { path: 'prayer-rosary-gatherings', lazy: async () => ({ Component: (await import('./pages/RosaryGatheringsPage')).default }) },
  { path: 'prayer-resources', lazy: async () => ({ Component: (await import('./pages/ResourcesPage')).default }) },
]
