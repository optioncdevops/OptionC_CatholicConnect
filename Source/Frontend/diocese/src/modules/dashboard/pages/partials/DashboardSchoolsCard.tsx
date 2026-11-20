import { Building2, GraduationCap, School, Share2, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { Grid } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { Panel, StatBlocks } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatAmount } from '@app/utilities/format'
import { useDashboardSchools } from '../../hooks/useDashboard'
import { DASHBOARD_TITLE } from '../../utils/dashboardUtils'

/** The menu route of the Catholic Schools page: only a role that may read it sees the card. */
const CATHOLIC_SCHOOLS_PATH = '/catholic-schools'

/** The answer of a diocese that is not linked to the school system (the card is then left out). */
const NOT_LINKED_STATUS = 409

/**
 * The Schools panel of the dashboard (the school figures of the legacy dashboard): the Catholic schools, those using OptionC and those sharing their data, and the
 * students of the sharing schools, as one open strip of counts. Shown only to a role that may read the Catholic Schools page, and left out for a diocese that is not
 * linked to the school system.
 */
export function DashboardSchoolsCard() {
  //#region Hooks
  const access = useFeatureAccess(CATHOLIC_SCHOOLS_PATH)
  const schools = useDashboardSchools(access.canRead)
  //#endregion

  //#region Render
  if (!access.canRead) return null
  if (schools.error instanceof ApiError && schools.error.status === NOT_LINKED_STATUS) return null
  const data = schools.data
  return (
    <Panel id="pnlDashboardSchools" title="Schools" icon={<Icon as={School} size="md" />}>
      {schools.error ? <Alert tone="danger" title={DASHBOARD_TITLE}>{errorMessage(schools.error)}</Alert> : null}
      {schools.isLoading ? (
        <Grid cols={4}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      ) : null}
      {data ? (
        <StatBlocks
          columns={4}
          items={[
            { label: 'Catholic Schools', value: formatAmount(data.catholicSchools), muted: data.catholicSchools === 0, icon: <Icon as={Building2} size="sm" /> },
            { label: 'Schools Using OptionC', value: `${formatAmount(data.usingOptionC)} / ${formatAmount(data.catholicSchools)}`, muted: data.usingOptionC === 0, icon: <Icon as={GraduationCap} size="sm" /> },
            { label: 'Schools Sharing Data', value: `${formatAmount(data.sharingData)} / ${formatAmount(data.catholicSchools)}`, muted: data.sharingData === 0, icon: <Icon as={Share2} size="sm" /> },
            { label: 'Students In Sharing Schools', value: formatAmount(data.students), muted: data.students === 0, icon: <Icon as={Users} size="sm" /> },
          ]}
        />
      ) : null}
    </Panel>
  )
  //#endregion
}
