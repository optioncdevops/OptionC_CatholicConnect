import { Building2, Sparkles } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { CardCell, CardGrid } from '@app/components/workspace'
import { formatCount } from '@app/utilities/format'
import { useSuperAdminDashboard } from '../../hooks/useDashboard'
import { DashboardKpi } from './DashboardKpi'

interface SuperAdminDashboardViewProps {
  pageTitle: string
}

/** The Super Admin counters (role 1; legacy `super-admin-dashboard`): every organisation, and those that joined this calendar year. No click action. */
export function SuperAdminDashboardView({ pageTitle }: SuperAdminDashboardViewProps) {
  //#region Hooks
  const { data, error } = useSuperAdminDashboard()
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <CardGrid>
        <Show when={data} fallback={<><CardCell span="6"><Skeleton height="lg" /></CardCell><CardCell span="6"><Skeleton height="lg" /></CardCell></>}>
          <DashboardKpi span="6" id="cardTotalOrganizations" label="Total Organizations Associated" value={formatCount(data?.overallCount)} hint="Over All" icon={<Icon as={Building2} size="lg" />} />
          <DashboardKpi span="6" id="cardNewOrganizations" label="Newly Joined Organizations" value={`${formatCount(data?.yearToDateCount)}/${formatCount(data?.overallCount)}`} hint="Year To Date" icon={<Icon as={Sparkles} size="lg" />} />
        </Show>
      </CardGrid>
    </Stack>
  )
  //#endregion
}
