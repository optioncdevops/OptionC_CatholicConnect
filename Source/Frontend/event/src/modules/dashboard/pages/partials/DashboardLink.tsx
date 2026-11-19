import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'

export interface DashboardLinkProps {
  /** Id of the link (`lnkDashboardUpcomingEvents`). */
  id: string
  /** The menu route of the page the figure belongs to (`/events`); without Read access to it the content is shown without a link. */
  feature: string
  /** The address to open: the route with its query (`/events?tab=upcoming`) or a detail page (`/events/12`). */
  to: string
  /** Router state for the opened page (`{ from: '/' }` lets the event page return to the dashboard). */
  state?: Record<string, string>
  children: ReactNode
}

/** Makes a dashboard card or row open the page it summarises; a role that cannot open that page sees the plain card. */
export function DashboardLink({ id, feature, to, state, children }: DashboardLinkProps) {
  const access = useFeatureAccess(feature)
  return access.canRead ? <Link id={id} to={to} state={state}>{children}</Link> : <>{children}</>
}
