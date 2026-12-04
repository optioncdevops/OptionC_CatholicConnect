import { Briefcase } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { IdentityCard, PageHeader, Show, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useDashboardAccount } from '../hooks/useDashboard'
import { accountFacts } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/** The dashboard of the Job Portal app: the greeting and the role and place of the signed-in account. The job figures come with the job pages (JP1). */
export default function DashboardPage() {
  //#region Hooks
  const user = useSession((state) => state.user)
  const { data: account, isLoading, error } = useDashboardAccount()
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader title={PAGE_TITLE} />
      <WelcomeBanner description="Your Job Portal account." />
      <Show when={!error} fallback={<Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>}>
        <Show when={!isLoading} fallback={<Skeleton height="md" />}>
          <IdentityCard id="cardAccountIdentity" title={user?.role ?? ''} subtitle={user?.name} icon={<Icon as={Briefcase} size="lg" />} facts={accountFacts(account)} />
        </Show>
      </Show>
    </Stack>
  )
  //#endregion
}
