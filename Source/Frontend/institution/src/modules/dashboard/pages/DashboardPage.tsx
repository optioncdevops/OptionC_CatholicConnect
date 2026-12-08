import { Briefcase, FileText, School, ShieldCheck, TriangleAlert, UserCheck, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, IdentityCard, PageHeader, Show, Stack, StatCard, WelcomeBanner } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboardCompliance, useDashboardCounts, useInstitutionSession } from '../hooks/useDashboard'
import { institutionFacts } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'
const DASHBOARD_PATH = '/'

/**
 * The dashboard of the Institution portal (feature 1, IN3-7): the welcome strip and the institution of the session (name, type, diocese) with the signed-in user's role;
 * with the Dashboard right also the counts of `Dashboard/GetDashboard` (current staff, staff who can sign in, documents and those expiring within 90 days, job roles) and the
 * Compliance Renewals card (IN5-8: the items overdue and due within 90 days, asked only with the Compliance Renewals right, feature 6). A Staff account without the Dashboard
 * right sees the welcome part only.
 */
export default function DashboardPage() {
  //#region Hooks
  const session = useInstitutionSession()
  const access = useFeatureAccess(DASHBOARD_PATH)
  const counts = useDashboardCounts(access.canRead)
  const complianceAccess = useFeatureAccess(PORTAL_PATHS.complianceRenewals)
  const compliance = useDashboardCompliance(access.canRead && complianceAccess.canRead)
  //#endregion

  //#region Functions
  const user = session.data?.user
  const figures = counts.data
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <WelcomeBanner description="Welcome to the Institution portal of Catholic Manager." />
      <Show when={session.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(session.error)}</Alert>
      </Show>
      <Show when={session.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={user}>
        <IdentityCard id="cardInstitutionIdentity" title={user?.institutionName ?? ''} icon={<Icon as={School} size="lg" />} facts={user ? institutionFacts(user) : []} />
      </Show>
      <Show when={access.canRead}>
        <Show when={counts.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(counts.error)}</Alert>
        </Show>
        <Show when={counts.isLoading}>
          <Grid cols="kpi">
            <Skeleton height="lg" />
            <Skeleton height="lg" />
            <Skeleton height="lg" />
            <Skeleton height="lg" />
          </Grid>
        </Show>
        <Show when={figures}>
          <Grid cols="cards-3">
            <StatCard id="lnkStatCurrentStaff" label="Current Staff" value={intToText(figures?.currentStaff ?? 0)} icon={<Icon as={Users} />} to={PORTAL_PATHS.staff} muted={!figures?.currentStaff} />
            <StatCard id="lnkStatSignInStaff" label="Staff Who Can Sign In" value={intToText(figures?.signInStaff ?? 0)} icon={<Icon as={UserCheck} />} tone="info" to={PORTAL_PATHS.staff} muted={!figures?.signInStaff} />
            <StatCard id="lnkStatJobRoles" label="Job Roles" value={intToText(figures?.jobRoles ?? 0)} icon={<Icon as={Briefcase} />} to={PORTAL_PATHS.jobRoles} muted={!figures?.jobRoles} />
            <StatCard id="lnkStatDocuments" label="Documents" value={intToText(figures?.documents ?? 0)} icon={<Icon as={FileText} />} to={PORTAL_PATHS.documents} muted={!figures?.documents} />
            <StatCard id="lnkStatDocumentsExpiring" label="Documents Expiring In 90 Days" value={intToText(figures?.documentsExpiring ?? 0)} icon={<Icon as={TriangleAlert} />} tone="warning" to={PORTAL_PATHS.documents} muted={!figures?.documentsExpiring} />
            <Show when={complianceAccess.canRead}>
              <StatCard
                id="lnkStatComplianceRenewals"
                label="Compliance Renewals Overdue"
                value={compliance.data ? intToText(compliance.data.overdue) : '-'}
                icon={<Icon as={ShieldCheck} />}
                tone="danger"
                hint={compliance.data ? `${intToText(compliance.data.dueIn90)} due within 90 days` : undefined}
                to={PORTAL_PATHS.complianceRenewals}
                muted={!compliance.data?.overdue}
              />
            </Show>
          </Grid>
        </Show>
      </Show>
    </Stack>
  )
  //#endregion
}
