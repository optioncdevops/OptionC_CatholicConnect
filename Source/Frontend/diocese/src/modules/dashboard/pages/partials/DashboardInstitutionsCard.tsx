import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Stack } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { Card, CardCell, CardLink, MetricList, type MetricItem } from '@app/components/workspace'
import type { useDashboardInstitutionsCard } from '../../hooks/useDashboardInstitutionsCard'
import type { DashboardInstitutionFigure } from '../../types/Dashboard.types'
import { DASHBOARD_TITLE, INSTITUTION_REPORT_PATH, formatCount, toInstitutionFigures, toInstitutionTypeFigures } from '../../utils/dashboardUtils'

export interface DashboardInstitutionsCardProps {
  /** The Institutions query of the dashboard (`useDashboardInstitutionsCard().institutions`). */
  institutions: ReturnType<typeof useDashboardInstitutionsCard>['institutions']
}

/** The figures that say how many institutions there are and whether they are open; the others say who owns them. */
const STATUS_KEYS: readonly string[] = ['total', 'active', 'closed']

/** The figures as metrics of the shared list. */
const toMetrics = (figures: readonly DashboardInstitutionFigure[]): MetricItem[] =>
  figures.map((figure) => ({ key: figure.key, label: figure.label, display: formatCount(figure.value), zero: figure.value === 0 }))

/**
 * The Institutions card (Institutions phase IN4): every institution of the diocese, active and closed, by owner kind, and the types with the most institutions (then Other), as the
 * API counts them. View Report opens the Institution Report. The page shows it only to a role that may read that report.
 */
export function DashboardInstitutionsCard({ institutions }: DashboardInstitutionsCardProps) {
  //#region Render
  const data = institutions.data
  const figures = data ? toInstitutionFigures(data) : []
  return (
    <CardCell span="12">
      <Card
        id="crdDashboardInstitutions"
        title="Institutions"
        actions={<CardLink id="lnkDashboardInstitutionsReport" to={INSTITUTION_REPORT_PATH} arrow description="View the institution report">View Report</CardLink>}
      >
        {institutions.error ? <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(institutions.error)}</Alert> : null}
        {institutions.isLoading ? (
          <Grid cols={2}>
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </Grid>
        ) : null}
        {data ? (
          <Stack gap={4}>
            <MetricList id="lstDashboardInstitutionStatus" heading="Status" variant="tiles" items={toMetrics(figures.filter((figure) => STATUS_KEYS.includes(figure.key)))} />
            <MetricList id="lstDashboardInstitutionOwners" heading="Owned By" variant="tiles" items={toMetrics(figures.filter((figure) => !STATUS_KEYS.includes(figure.key)))} />
            <MetricList id="lstDashboardInstitutionTypes" heading="By Type" variant="tiles" items={toMetrics(toInstitutionTypeFigures(data))} note={data.types.length === 0 ? 'No institutions yet.' : undefined} />
          </Stack>
        ) : null}
      </Card>
    </CardCell>
  )
  //#endregion
}
