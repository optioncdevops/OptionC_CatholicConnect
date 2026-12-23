import { CalendarCheck, CalendarClock, Church, CircleAlert, Cross, Flag, Handshake, Landmark, Layers, Map, School, UserRound, Users, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Grid, Text } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { KpiCard, type KpiTone } from '@app/components/workspace'
import type { HealthCompareMode, HealthKpi } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'
import { kpiTrend } from '../../utils/healthDashboardUtils'

const KPI_LOOK: Record<string, { icon: AppIconComponent; tone: KpiTone }> = {
  totalParishes: { icon: Church, tone: 'primary' },
  activeParishes: { icon: Church, tone: 'success' },
  inactiveParishes: { icon: Church, tone: 'warning' },
  vicariates: { icon: Map, tone: 'info' },
  totalClergy: { icon: Users, tone: 'primary' },
  diocesanPriests: { icon: UserRound, tone: 'info' },
  religiousPriests: { icon: UserRound, tone: 'secondary' },
  deacons: { icon: UserRound, tone: 'info' },
  bishops: { icon: Cross, tone: 'primary' },
  religiousInstitutes: { icon: Landmark, tone: 'secondary' },
  religiousCommunities: { icon: Handshake, tone: 'secondary' },
  activeMinistries: { icon: Layers, tone: 'success' },
  institutions: { icon: School, tone: 'info' },
  schools: { icon: School, tone: 'primary' },
  students: { icon: Users, tone: 'success' },
  teachers: { icon: UserRound, tone: 'info' },
  healthcare: { icon: Cross, tone: 'danger' },
  charities: { icon: Handshake, tone: 'secondary' },
  totalActivities: { icon: Flag, tone: 'primary' },
  completedActivities: { icon: CalendarCheck, tone: 'success' },
  pendingActivities: { icon: CalendarClock, tone: 'warning' },
  overdueActivities: { icon: CircleAlert, tone: 'danger' },
}

export interface HealthKpiGridProps {
  kpis: HealthKpi[]
  compareMode: HealthCompareMode
}

/**
 * The KPI cards of the overview: the current figure, and under it the change against the comparison period (only when one is chosen and the figure has a source). A figure with no source shows a dash and
 * the API's `missingSource` text in place of a trend; Pending and Overdue are two separate cards.
 */
export function HealthKpiGrid({ kpis, compareMode }: HealthKpiGridProps) {
  //#region Render
  return (
    <Grid cols={6} gap={3}>
      {kpis.map((kpi) => {
        const look = KPI_LOOK[kpi.key] ?? { icon: Flag, tone: 'primary' as KpiTone }
        const trend = kpiTrend(kpi, compareMode)
        const noteTone = trend?.tone === 'success' ? 'success' : trend?.tone === 'danger' ? 'danger' : 'muted'
        const note = !kpi.available ? 'No data source' : trend?.text
        return (
          <KpiCard
            key={kpi.key}
            id={`crdHealth${kpi.key.charAt(0).toUpperCase()}${kpi.key.slice(1)}`}
            label={kpi.label}
            description={kpi.available ? undefined : (kpi.missingSource ?? undefined)}
            value={kpi.available && kpi.current !== null ? formatCount(kpi.current) : '-'}
            zero={!kpi.available || kpi.current === 0}
            icon={<Icon as={look.icon} />}
            tone={kpi.available ? look.tone : undefined}
            actions={note ? <Text size="xs" tone={noteTone}>{note}</Text> : undefined}
          />
        )
      })}
    </Grid>
  )
  //#endregion
}
