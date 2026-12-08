import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { Card, CardCell, MetricList, type MetricItem } from '@app/components/workspace'
import type { useDashboardSchoolsCard } from '../../hooks/useDashboardSchoolsCard'
import { DASHBOARD_TITLE, formatCount } from '../../utils/dashboardUtils'

export interface DashboardSchoolsCardProps {
  /** The Schools query of the dashboard (`useDashboardSchoolsCard().schools`). */
  schools: ReturnType<typeof useDashboardSchoolsCard>['schools']
}

/**
 * The Schools card (the school figures of the legacy dashboard): Catholic schools, those using OptionC and those sharing their data (as "n / total"), and the students of
 * the sharing schools. The page shows it only to a role that may read the Catholic Schools and for a diocese linked to the school system.
 */
export function DashboardSchoolsCard({ schools }: DashboardSchoolsCardProps) {
  //#region Render
  const data = schools.data
  const items: MetricItem[] = data
    ? [
        { key: 'schools', label: 'Catholic Schools', display: formatCount(data.catholicSchools), zero: data.catholicSchools === 0 },
        { key: 'students', label: 'Students In Sharing Schools', display: formatCount(data.students), zero: data.students === 0 },
        { key: 'using', label: 'Schools Using OptionC', display: `${formatCount(data.usingOptionC)} / ${formatCount(data.catholicSchools)}`, zero: data.usingOptionC === 0 },
        { key: 'sharing', label: 'Schools Sharing Data', display: `${formatCount(data.sharingData)} / ${formatCount(data.catholicSchools)}`, zero: data.sharingData === 0 },
      ]
    : []
  return (
    <CardCell span="5" stretch>
      <Card id="crdDashboardSchools" title="Schools">
        {schools.error ? <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(schools.error)}</Alert> : null}
        {schools.isLoading ? (
          <Grid cols={2}>
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </Grid>
        ) : null}
        {data ? <MetricList id="lstDashboardSchools" items={items} compact /> : null}
      </Card>
    </CardCell>
  )
  //#endregion
}