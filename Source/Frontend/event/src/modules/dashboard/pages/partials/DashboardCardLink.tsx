import { CardLink } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'

export interface DashboardCardLinkProps {
  /** Id of the link (`lnkDashboardTotalEvents`). */
  id: string
  /** The menu route of the page the link opens (`/events`); a role without Read access to it sees no link. */
  feature: string
  /** The address to open: the route with its query (`/events?tab=all`). */
  to: string
  children: string
  /** What a screen reader hears when the visible text alone is ambiguous. */
  description?: string
  /** Draw the link as a small outline button (the KPI cards). */
  outline?: boolean
}

/** A link of a dashboard card (View All ...) that is drawn only when the signed-in role can open the page. */
export function DashboardCardLink({ id, feature, to, children, description, outline }: DashboardCardLinkProps) {
  const access = useFeatureAccess(feature)
  return access.canRead ? <CardLink id={id} to={to} arrow outline={outline} description={description}>{children}</CardLink> : null
}
