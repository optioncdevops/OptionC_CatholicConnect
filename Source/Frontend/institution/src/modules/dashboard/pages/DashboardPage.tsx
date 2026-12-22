import type { ReactNode } from 'react'
import { Briefcase, FileText, School, ShieldCheck, TriangleAlert, UserCheck, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, IdentityCard, PageHeader, Show, Stack, Text, WelcomeBanner, MetricBar } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Icon, Skeleton } from '@app/components/ui'
import { CardGrid, CardLink, KpiCard, type KpiTone, CardCell } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboardCompliance, useDashboardCounts, useInstitutionSession } from '../hooks/useDashboard'
import { institutionFacts } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'
const DASHBOARD_PATH = '/'

interface KpiTileProps { id: string; label: string; /** The count; null while it is not known (shown as a dash). */ value: number | null; icon: ReactNode; tone: KpiTone; hint?: string; to: string }

/** One count of the dashboard: a compact soft-coloured card with the label, the figure and an outline View All link to the page behind it. */
function KpiTile({ id, label, value, icon, tone, hint, to }: KpiTileProps) {
  return (
    <KpiCard
      id={`crd${id}`}
      label={label}
      value={value === null ? '-' : intToText(value)}
      zero={!value}
      icon={icon}
      tone={tone}
      actions={(
        <>
          <Text tone="muted" size="sm">{hint ?? ''}</Text>
          <CardLink id={`lnk${id}`} to={to} arrow outline description={`View all: ${label}`}>View All</CardLink>
        </>
      )}
    />
  )
}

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
          <CardGrid>
            <CardCell span="12">
              <MetricBar>
                <KpiTile id="CurrentStaff" label="Current Staff" value={figures?.currentStaff ?? 0} icon={<Icon as={Users} size="lg" />} tone="primary" to={PORTAL_PATHS.staff} />
                <KpiTile id="SignInStaff" label="Staff Who Can Sign In" value={figures?.signInStaff ?? 0} icon={<Icon as={UserCheck} size="lg" />} tone="info" to={PORTAL_PATHS.staff} />
                <KpiTile id="JobRoles" label="Job Roles" value={figures?.jobRoles ?? 0} icon={<Icon as={Briefcase} size="lg" />} tone="success" to={PORTAL_PATHS.jobRoles} />
                <KpiTile id="Documents" label="Documents" value={figures?.documents ?? 0} icon={<Icon as={FileText} size="lg" />} tone="primary" to={PORTAL_PATHS.documents} />
                <KpiTile id="DocumentsExpiring" label="Documents Expiring In 90 Days" value={figures?.documentsExpiring ?? 0} icon={<Icon as={TriangleAlert} size="lg" />} tone="warning" to={PORTAL_PATHS.documents} />
              </MetricBar>
            </CardCell>
            <Show when={complianceAccess.canRead}>
              <CardCell span="12">
                <MetricBar>
                  <KpiTile
                    id="ComplianceRenewals"
                    label="Compliance Renewals Overdue"
                    value={compliance.data?.overdue ?? null}
                    icon={<Icon as={ShieldCheck} size="lg" />}
                    tone="danger"
                    hint={compliance.data ? `${intToText(compliance.data.dueIn90)} due within 90 days` : undefined}
                    to={PORTAL_PATHS.complianceRenewals}
                  />
                </MetricBar>
              </CardCell>
            </Show>
          </CardGrid>
        </Show>
      </Show>
    </Stack>
  )
  //#endregion
}
