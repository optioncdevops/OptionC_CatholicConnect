import { useState } from 'react'
import { Activity, CalendarClock, CircleAlert, Church, FileText, Home, Landmark, TrendingUp } from '@app/components/icons/fontAwesome'
import { Grid, Stack, Text } from '@app/components/layout'
import { BarChartCard, AreaChartCard, DonutChartCard } from '@app/components/charts'
import { Badge, Icon, SecondaryCard, SegmentedControl } from '@app/components/ui'
import { KpiCard, type KpiTone } from '@app/components/workspace'
import type { HealthCompareMode, HealthFigure, HealthOverview } from '../../types/HealthDashboard.types'
import { formatCount } from '../../utils/dashboardUtils'
import { GROWTH_SERIES, growthSeries, toDatums, type GrowthSeries } from '../../utils/healthDashboardUtils'
import { HealthKpiGrid } from './HealthKpiGrid'
import { HealthMissing } from './HealthMissing'

type OverviewView = 'figures' | 'growth' | 'distribution' | 'operations'

const VIEWS = [
  { key: 'figures', id: 'segOverviewFigures', label: 'Key Figures' },
  { key: 'growth', id: 'segOverviewGrowth', label: 'Annual Growth' },
  { key: 'distribution', id: 'segOverviewDistribution', label: 'Distribution' },
  { key: 'operations', id: 'segOverviewOperations', label: 'Monitoring' },
] as const

export interface HealthOverviewTabProps {
  overview: HealthOverview
  compareMode: HealthCompareMode
}

interface MonitorDefinition {
  key: keyof HealthOverview['monitoring']
  label: string
  icon: typeof Church
  tone: KpiTone
}

const MONITORS: readonly MonitorDefinition[] = [
  { key: 'pendingApprovals', label: 'Pending Approvals', icon: FileText, tone: 'warning' },
  { key: 'overdueActivities', label: 'Overdue Activities', icon: CalendarClock, tone: 'danger' },
  { key: 'parishesMissingInformation', label: 'Parishes Missing Information', icon: Church, tone: 'warning' },
  { key: 'expiringDocuments', label: 'Expiring Documents', icon: FileText, tone: 'warning' },
]

/** One monitored figure as a card; with no source the card says so and the API's text is its tooltip. */
function monitorValue(figure: HealthFigure): string {
  return figure.available && figure.value !== null ? formatCount(figure.value) : '-'
}

/**
 * The landing tab: five views of one viewport each (no page scroll): the KPI cards with the change against the comparison period, the annual growth of one series at a time, the organizational
 * distribution, the operational monitoring, and the Diocese Life cards the dashboard had before. Nothing is drawn from a figure the API did not give: a series without a source says so.
 */
export function HealthOverviewTab({ overview, compareMode }: HealthOverviewTabProps) {
  //#region States
  const [view, setView] = useState<OverviewView>('figures')
  const [series, setSeries] = useState<GrowthSeries>('parishes')
  //#endregion

  //#region Functions
  const growth = growthSeries(overview.growth, series)
  const seriesLabel = GROWTH_SERIES.find((item) => item.key === series)?.label ?? ''
  //#endregion

  //#region Render
  return (
    <Stack gap={3}>
      <SegmentedControl id="segOverviewView" label="Overview View" items={[...VIEWS]} value={view} onChange={setView} />
      {view === 'figures' ? <HealthKpiGrid kpis={overview.kpis} compareMode={compareMode} /> : null}
      {view === 'growth' ? (
        <Grid cols="2-1" gap={3}>
          <Stack gap={2}>
            <SegmentedControl id="segGrowthSeries" label="Growth Series" items={GROWTH_SERIES.map((item) => ({ key: item.key, id: `segGrowth${item.key.charAt(0).toUpperCase()}${item.key.slice(1)}`, label: item.label }))} value={series} onChange={setSeries} />
            {growth.hasSource
              ? (series === 'parishes'
                ? <AreaChartCard title={`${seriesLabel} By Year`} data={growth.data} height={190} />
                : <BarChartCard title={`${seriesLabel} By Year`} data={growth.data} height={190} />)
              : <SecondaryCard title={`${seriesLabel} By Year`}><HealthMissing source={`No yearly history of ${seriesLabel.toLowerCase()} is recorded in the system.`} /></SecondaryCard>}
          </Stack>
          <SecondaryCard title="Missing History">
            {overview.dataGaps.length === 0 ? <Text tone="muted">Every series has a data source.</Text> : (
              <Stack gap={2}>
                {overview.dataGaps.map((gap) => <Text key={gap} size="xs" tone="muted"><Icon as={TrendingUp} size="sm" /> {gap}</Text>)}
              </Stack>
            )}
          </SecondaryCard>
        </Grid>
      ) : null}
      {view === 'distribution' ? (
        <Grid cols={2} gap={3}>
          <BarChartCard title="Parishes By Deanery" data={toDatums(overview.distribution.parishesByVicariate)} height={150} emptyTitle="No Parishes Yet" />
          <BarChartCard title="Clergy By Parish" data={toDatums(overview.distribution.clergyByParish)} height={150} emptyTitle="No Clergy Assignments" />
          <DonutChartCard title="Ministries By Level" data={toDatums(overview.distribution.ministriesByLevel)} totalLabel="Ministries" height={150} emptyTitle="No Ministries Yet" />
          <DonutChartCard title="Religious Institute Presence" data={toDatums(overview.distribution.institutesPresence)} totalLabel="Institutes" height={150} emptyTitle="No Institutes Yet" />
        </Grid>
      ) : null}
      {view === 'operations' ? (
        <Stack gap={3}>
          <Grid cols={5} gap={3}>
            {MONITORS.map((monitor) => {
              const figure = overview.monitoring[monitor.key]
              return <KpiCard key={monitor.key} id={`crdHealth${monitor.key.charAt(0).toUpperCase()}${monitor.key.slice(1)}`} label={monitor.label} description={figure.available ? undefined : (figure.missingSource ?? undefined)} value={monitorValue(figure)} zero={!figure.available || figure.value === 0} icon={<Icon as={monitor.icon} />} tone={figure.available ? monitor.tone : undefined} actions={figure.available ? undefined : <Text size="xs" tone="muted">No data source</Text>} />
            })}
          </Grid>
          <SecondaryCard title="Needs Attention" actions={<Badge tone={overview.alerts.length > 0 ? 'warning' : 'success'}>{overview.alerts.length}</Badge>}>
            {overview.alerts.length === 0 ? <Text tone="muted"><Icon as={Activity} size="sm" /> Nothing needs attention for the selected period.</Text> : (
              <Stack gap={1}>
                {overview.alerts.slice(0, 5).map((alert) => <Text key={alert.key} size="sm"><Icon as={alert.severity === 'error' ? CircleAlert : Home} size="sm" /> {alert.text}</Text>)}
                {overview.alerts.length > 5 ? <Text size="xs" tone="muted">{`${formatCount(overview.alerts.length - 5)} more in the Alerts list.`}</Text> : null}
              </Stack>
            )}
          </SecondaryCard>
          <Text size="xs" tone="muted"><Icon as={Landmark} size="sm" /> Each indicator is shown on its own; there is no combined score.</Text>
        </Stack>
      ) : null}
    </Stack>
  )
  //#endregion
}
