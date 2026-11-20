import { Building2, Sparkles } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { formatCount } from '@app/utilities/format'
import { useSuperAdminDashboard } from '../../hooks/useDashboard'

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
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Grid cols={2}>
        <Show when={data} fallback={<><Skeleton height="lg" /><Skeleton height="lg" /></>}>
          <StatCard id="cardTotalOrganizations" label="Total Organizations Associated" value={formatCount(data?.overallCount)} hint="Over All" icon={<Icon as={Building2} />} />
          <StatCard
            id="cardNewOrganizations"
            label="Newly Joined Organizations"
            value={`${formatCount(data?.yearToDateCount)}/${formatCount(data?.overallCount)}`}
            hint="Year To Date"
            icon={<Icon as={Sparkles} />}
            tone="info"
          />
        </Show>
      </Grid>
    </Stack>
  )
  //#endregion
}
