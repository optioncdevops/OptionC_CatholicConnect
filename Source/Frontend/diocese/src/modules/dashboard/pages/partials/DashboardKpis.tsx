import { MetricBar } from '@app/components/layout'
import { Church, Landmark, Map, Plus, UserRound, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Button, Icon } from '@app/components/ui'
import { CardCell, CardLink, KpiCard, type KpiTone } from '@app/components/workspace'
import type { DashboardActions } from '../../hooks/useDashboardActions'
import type { DashboardCounts } from '../../types/Dashboard.types'
import { toHeadlineStats } from '../../utils/dashboardUtils'

export interface DashboardKpisProps {
  counts: DashboardCounts
  actions: DashboardActions
}

interface KpiDefinition {
  key: keyof DashboardCounts
  /** The key of the create shortcut in the Add New list. */
  action: string
  singular: string
  icon: AppIconComponent
  /** The soft colour of its card, chosen for what it counts (the Event and Donor KPI cards). */
  tone: KpiTone
}

const KPIS: readonly KpiDefinition[] = [
  { key: 'parishes', action: 'parish', singular: 'Parish', icon: Church, tone: 'primary' },
  { key: 'pastors', action: 'pastor', singular: 'Pastor', icon: UserRound, tone: 'info' },
  { key: 'vicariates', action: 'vicariate', singular: 'Deanery', icon: Map, tone: 'warning' },
  { key: 'institutes', action: 'institute', singular: 'Institute', icon: Landmark, tone: 'success' },
]

/**
 * The four headline counts as four separate cards of one size (Parishes, Pastors, Vicariates, Institutes): the figure on the left, a tile of its own shape on the right,
 * View All and Add along the bottom. A role that may not create the record sees no Add; a count of zero says so and makes Add the first action. Nothing here is invented:
 * the figures are the real counts and the routes are the ones the menu already has.
 */
export function DashboardKpis({ counts, actions }: DashboardKpisProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const stats = toHeadlineStats(counts)
  return (
    <CardCell span="12">
      <MetricBar>
      {KPIS.map((kpi) => {
        const stat = stats.find((item) => item.key === kpi.key)
        const label = stat?.label ?? kpi.singular
        const zero = stat?.value === '0'
        const create = actions.all.find((action) => action.key === kpi.action)
        const suffix = kpi.key.charAt(0).toUpperCase() + kpi.key.slice(1)
        const viewAll = stat?.to ? <CardLink id={`lnkStat${suffix}`} to={stat.to} arrow outline description={`View all ${label.toLowerCase()}`}>View All</CardLink> : null
        const add = create ? (
          <Button id={`btnAdd${kpi.singular}`} variant="outline" size="xs" startIcon={<Icon as={Plus} size="sm" />} aria-label={create.label} onClick={() => { void navigate(create.to) }}>
            Add
          </Button>
        ) : null
        return (
          <KpiCard
            key={kpi.key}
            id={`crdDashboard${suffix}`}
            label={label}
            value={stat?.value ?? '-'}
            zero={zero}
            tone={kpi.tone}
            icon={<Icon as={kpi.icon} size="lg" />}
            actions={<>{viewAll}{add}</>}
          />
        )
      })}
      </MetricBar>
    </CardCell>
  )
  //#endregion
}