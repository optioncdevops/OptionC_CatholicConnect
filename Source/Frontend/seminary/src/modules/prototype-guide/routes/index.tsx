import type { RouteObject } from 'react-router-dom'

/** The Prototype Guide (prototype only; open to every signed-in person). */
export const prototypeGuideRoutes: RouteObject[] = [
  { path: 'prototype-guide', lazy: async () => ({ Component: (await import('../pages/PrototypeGuidePage')).default }) },
]
