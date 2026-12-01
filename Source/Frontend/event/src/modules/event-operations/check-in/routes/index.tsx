import type { RouteObject } from 'react-router-dom'

/**
 * The Check-In screen (feature 29, menu path `/check-in`) has no route of its own: the scan box and the attendee list of one event are the Check-In section of the Registrations
 * page (`/check-in` is a route of the Orders module, `CheckInPanel`).
 */
export const checkInRoutes: RouteObject[] = []
