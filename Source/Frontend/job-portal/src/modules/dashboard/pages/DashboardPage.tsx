import { Briefcase } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { IdentityCard, Show, Stack, WelcomeBanner } from '@app/components/layout'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { PageToolbar } from '@app/components/workspace'
import { isPosterRole, isSeekerRole } from '@app/config/app.config'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useSession } from '@app/stores/sessionStore'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { useDashboardAccount } from '../hooks/useDashboard'
import { accountFacts, welcomeText } from '../utils/dashboardUtils'
import { PosterDashboardView } from './partials/PosterDashboardView'
import { SeekerDashboardView } from './partials/SeekerDashboardView'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Job Portal app (`/`, every role, the landing page; PHASE.md JP9 D9-1, the Donor shape): today's date, the greeting, the role and place
 * of the signed-in account, then by `roleId` the poster view (portal roles 2 to 4) or the seeker view (portal role 1). The API checks the role again on every call.
 */
export default function DashboardPage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const user = useSession((state) => state.user)
  const roleId = useSession((state) => state.user?.roleId)
  const { data: account, isLoading, error } = useDashboardAccount()
  //#endregion

  //#region States
  const isPoster = isPosterRole(roleId)
  const isSeeker = isSeekerRole(roleId)
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageToolbar id="txtPageTitle" caption={formatLongDate(todayIsoDate())} title={PAGE_TITLE} />
      <WelcomeBanner description={welcomeText(isPoster, isSeeker)} />
      <Show when={!error} fallback={<Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>}>
        <Show when={!isLoading} fallback={<Skeleton height="md" />}>
          <IdentityCard id="cardAccountIdentity" title={user?.role ?? ''} subtitle={user?.name} icon={<Icon as={Briefcase} size="lg" />} facts={accountFacts(account)} />
        </Show>
      </Show>
      <Show when={isPoster}>
        <PosterDashboardView pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={isSeeker}>
        <SeekerDashboardView pageTitle={PAGE_TITLE} />
      </Show>
    </Stack>
  )
  //#endregion
}
