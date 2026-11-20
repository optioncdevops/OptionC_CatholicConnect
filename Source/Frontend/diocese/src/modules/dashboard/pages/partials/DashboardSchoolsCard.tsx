import { Building2, GraduationCap, Share2, Users } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { Grid, StatCard } from '@app/components/layout'
import { Alert, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatAmount } from '@app/utilities/format'
import { useDashboardSchools } from '../../hooks/useDashboard'
import { DASHBOARD_TITLE } from '../../utils/dashboardUtils'

/** The menu route of the Catholic Schools page: only a role that may read it sees the card. */
const CATHOLIC_SCHOOLS_PATH = '/catholic-schools'

/** The answer of a diocese that is not linked to the school system (the card is then left out). */
const NOT_LINKED_STATUS = 409

/**
 * The Schools card of the dashboard (the school figures of the legacy dashboard): the Catholic schools, those using OptionC and those
 * sharing their data, and the students of the sharing schools. Shown only to a role that may read the Catholic Schools page, and left out
 * for a diocese that is not linked to the school system.
 */
export function DashboardSchoolsCard() {
  //#region Hooks
  const access = useFeatureAccess(CATHOLIC_SCHOOLS_PATH)
  const schools = useDashboardSchools(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  if (schools.error instanceof ApiError && schools.error.status === NOT_LINKED_STATUS) return null
  return (
    <PrimaryCard title="Schools">
      {schools.error ? <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(schools.error)}</Alert> : null}
      {schools.isLoading ? (
        <Grid cols={4}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      ) : null}
      {schools.data ? (
        <Grid cols={4}>
          <StatCard label="Catholic Schools" value={formatAmount(schools.data.catholicSchools)} icon={<Icon as={Building2} size="lg" />} />
          <StatCard label="Schools Using OptionC" value={`${formatAmount(schools.data.usingOptionC)} / ${formatAmount(schools.data.catholicSchools)}`} icon={<Icon as={GraduationCap} size="lg" />} tone="info" />
          <StatCard label="Schools Sharing Data" value={`${formatAmount(schools.data.sharingData)} / ${formatAmount(schools.data.catholicSchools)}`} icon={<Icon as={Share2} size="lg" />} tone="warning" />
          <StatCard label="Students In Sharing Schools" value={formatAmount(schools.data.students)} icon={<Icon as={Users} size="lg" />} />
        </Grid>
      ) : null}
    </PrimaryCard>
  )
  //#endregion
}
