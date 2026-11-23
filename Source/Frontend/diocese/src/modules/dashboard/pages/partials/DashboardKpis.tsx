import { Church, Landmark, Map, UserRound } from '@app/components/icons/fontAwesome'
import { Icon } from '@app/components/ui'
import { MetricGrid, MetricTile } from '@app/components/workspace'
import type { DashboardActions } from '../../hooks/useDashboardActions'
import type { DashboardCounts } from '../../types/Dashboard.types'
import { toHeadlineStats } from '../../utils/dashboardUtils'

export interface DashboardKpisProps {
  counts: DashboardCounts
  actions: DashboardActions
}

/** The four headline counts as white tiles floating in the hero (Parishes the large focal tile); a tile opens its module and the vicariate and institute tiles offer "+ Add" to a role that may add. */
export function DashboardKpis({ counts, actions }: DashboardKpisProps) {
  //#region Render
  const stats = toHeadlineStats(counts)
  const stat = (key: keyof DashboardCounts) => stats.find((item) => item.key === key)
  const parishes = stat('parishes')
  const pastors = stat('pastors')
  const vicariates = stat('vicariates')
  const institutes = stat('institutes')
  return (
    <MetricGrid>
      <MetricTile id="lnkStatParishes" label="Parishes" value={parishes?.value ?? '-'} to={parishes?.to} accent="purple" icon={<Icon as={Church} size="md" />} />
      <MetricTile id="lnkStatPastors" label="Pastors" value={pastors?.value ?? '-'} to={pastors?.to} accent="gold" icon={<Icon as={UserRound} size="md" />} />
      <MetricTile id="lnkStatVicariates" label="Vicariates" value={vicariates?.value ?? '-'} to={vicariates?.to} accent="blue" icon={<Icon as={Map} size="md" />} action={actions.canAddVicariate ? { id: 'lnkKpiAddVicariate', label: 'Add', to: '/add-vicariate' } : undefined} />
      <MetricTile id="lnkStatInstitutes" label="Institutes" value={institutes?.value ?? '-'} to={institutes?.to} accent="green" icon={<Icon as={Landmark} size="md" />} action={actions.canAddInstitute ? { id: 'lnkKpiAddInstitute', label: 'Add', to: '/add-institute' } : undefined} />
    </MetricGrid>
  )
  //#endregion
}
