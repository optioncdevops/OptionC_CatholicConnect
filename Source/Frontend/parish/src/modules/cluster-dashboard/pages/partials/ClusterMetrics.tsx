import { BookOpen, Building2, Church, ClipboardList, Droplet, Flame, HandHeart, Handshake, Home, Inbox, Landmark, Mail, Network, School, Sparkles, Users } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { MetricGrid } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import type { ClusterMetric } from '../../types/ClusterDashboard.types'

/** The icon of each tile, by its id (a figure key or a sum); any other tile shows a building. */
const METRIC_ICONS: Readonly<Record<string, AppIconComponent>> = {
  parishes: Church, families: Home, members: Users, councils: Landmark, associations: Handshake, communities: Network, institutions: School, groups: Landmark,
  baptisms: Droplet, firstCommunions: BookOpen, confirmations: Flame, marriages: HandHeart, funerals: Church, anointings: Sparkles, sacraments: Droplet,
  sacramentRequests: ClipboardList, pendingSacramentRequests: Inbox, pendingMassRequests: Mail, pendingApprovals: Inbox,
}

export interface ClusterMetricsProps {
  /** Id of the tile list (`lstClusterSacraments`). */
  id: string
  items: readonly ClusterMetric[]
}

/** A group of counts of the Cluster Dashboard as tiles (two on a phone, three from a tablet up), each with its icon; a zero is drawn quiet. */
export function ClusterMetrics({ id, items }: ClusterMetricsProps) {
  return <MetricGrid id={id} items={items.map((item) => ({ id: item.id, label: item.label, value: intToText(item.value), zero: item.value === 0, icon: <Icon as={METRIC_ICONS[item.id] ?? Building2} size="md" /> }))} />
}
