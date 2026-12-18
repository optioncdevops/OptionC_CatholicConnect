import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Stack } from '@app/components/layout'
import { School } from '@app/components/icons/fontAwesome'
import { PortalCard } from '@app/components/portal'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { CardLink, MetricGrid, type MetricItem } from '@app/components/workspace'
import type { useDashboardInstitutionsCard } from '../../hooks/useDashboardInstitutionsCard'
import type { DashboardInstitutionFigure } from '../../types/Dashboard.types'
import { INSTITUTION_REPORT_PATH, formatCount, toInstitutionFigures, toInstitutionTypeFigures } from '../../utils/dashboardUtils'

/** The page title of the dashboard (the title of the card's failed-load alert). */
const DASHBOARD_TITLE = 'Dashboard'

export interface DashboardInstitutionsCardProps {
  /** The Institutions query of the dashboard (`useDashboardInstitutionsCard().institutions`). */
  institutions: ReturnType<typeof useDashboardInstitutionsCard>['institutions']
}

/** The figures as metrics of the shared list. */
const toMetrics = (figures: readonly DashboardInstitutionFigure[]): MetricItem[] =>
  figures.map((figure) => ({ id: figure.key, label: figure.label, value: formatCount(figure.value), zero: figure.value === 0 }))

/**
 * The Institutions report card (Institutions phase IN4): the institutions the parish and its missions own, are located in or support, active and closed, by owner kind, and the types with the most institutions (then Other), as the
 * API counts them, on a neutral bento card. View Report opens the Institution Report. The page shows it only to a role that may read that report.
 */
export function DashboardInstitutionsCard({ institutions }: DashboardInstitutionsCardProps) {
  //#region Render
  const data = institutions.data
  return (
    <PortalCard
      id="crdDashboardInstitutions"
      title="Institutions Report"
      description="Owned, supported and located-in institutions, and the leading types"
      icon={<Icon as={School} size="md" />}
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
          <MetricGrid id="lstDashboardInstitutions" items={toMetrics(toInstitutionFigures(data))} />
          <MetricGrid id="lstDashboardInstitutionTypes" items={toMetrics(toInstitutionTypeFigures(data))} />
        </Stack>
      ) : null}
    </PortalCard>
  )
  //#endregion
}
