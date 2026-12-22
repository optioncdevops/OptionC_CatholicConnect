import { School, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Show, Stack, StatCard, WelcomeBanner, MetricBar } from '@app/components/layout'
import { Alert, Button, Icon, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboard, useDashboardInstitutions } from '../hooks/useDashboard'
import { DASHBOARD_TILES, INSTITUTIONS_PATH, INSTITUTION_REPORT_PATH, toInstitutionTiles } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Congregation portal: one count card per figure of `Dashboard/GetDashboard` (dioceses, houses, members, in formation, away now,
 * overdue returns, pending approvals), scoped by the API to the signed-in user's congregation, province or house; then the Institutions tiles (IN4: total, active, closed and
 * the top types, `InstitutionReport/GetInstitutionReportSummary`), only for an account that may read the Institutions menu (a Provincial).
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { congregationName } = usePortalRole()
  const dashboard = useDashboard()
  const institutionsAccess = useFeatureAccess(INSTITUTIONS_PATH)
  const institutions = useDashboardInstitutions(institutionsAccess.canRead)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={() => { void navigate('/profile') }}>My Profile</Button>}
      />
      <WelcomeBanner description={congregationName ? `Here's what's happening across ${congregationName}.` : "Here's what's happening across your congregation."} />
      <Show when={dashboard.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>
      </Show>
      <Show when={!dashboard.error}>
        <MetricBar>
          {DASHBOARD_TILES.map((tile) => (dashboard.isLoading
            ? <Skeleton key={tile.key} height="lg" />
            : <StatCard key={tile.key} label={tile.label} value={intToText(dashboard.data?.[tile.key] ?? 0)} tone={tile.tone} icon={<Icon as={tile.icon} />} />))}
        </MetricBar>
      </Show>
      <Show when={institutionsAccess.canRead && institutions.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(institutions.error)}</Alert>
      </Show>
      <Show when={institutionsAccess.canRead && !institutions.error}>
        <MetricBar>
          {institutions.isLoading
            ? <Skeleton height="lg" />
            : (institutions.data ? toInstitutionTiles(institutions.data) : []).map((tile) => (
              <StatCard key={tile.key} id={`lnkStatInstitutions${tile.key}`} label={tile.label} value={intToText(tile.value)} muted={tile.value === 0} tone="primary" icon={<Icon as={School} />} to={INSTITUTION_REPORT_PATH} />
            ))}
        </MetricBar>
      </Show>
    </Stack>
  )
  //#endregion
}
