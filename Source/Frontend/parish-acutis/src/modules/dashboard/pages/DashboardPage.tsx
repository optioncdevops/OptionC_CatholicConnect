import { Church, Landmark, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Heading, PageHeader, Show, Stack, StatCard, WelcomeBanner } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboardSummary } from '../hooks/useDashboard'
import type { DashboardCount } from '../types/Dashboard.types'
import { DASHBOARD_CUSTOMERS_TYPES } from '../utils/dashboardUtils'

const PAGE_TITLE = 'Dashboard'

/**
 * The landing page of the Parish Acutis app: the number of dioceses and of parishes, each with the split by Customers Type (Active Customers,
 * Non-Customers, Former Customers, Temporarily Closed), read in one call. It links to the profile page (`/profile`), because the account menu of
 * the layout is shared code that has no Profile entry.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, error } = useDashboardSummary()
  //#endregion

  //#region Handlers
  const openProfile = () => { void navigate('/profile') }
  //#endregion

  //#region Render
  const sections: { id: string; title: string; icon: typeof Landmark; count: DashboardCount | undefined }[] = [
    { id: 'Dioceses', title: 'Dioceses', icon: Landmark, count: data?.dioceses },
    { id: 'Parishes', title: 'Parishes', icon: Church, count: data?.parishes },
  ]

  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <WelcomeBanner description="Choose a page from the menu to get started." />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {sections.map((section) => (
        <PrimaryCard key={section.id} id={`section${section.id}`}>
          <Stack gap={4}>
            <Heading level={3}>{section.title}</Heading>
            <Show when={isLoading} fallback={
              <Grid cols="kpi-5">
                <StatCard id={`txt${section.id}Total`} label={`Total ${section.title}`} value={intToText(section.count?.total)} icon={<Icon as={section.icon} />} muted={!section.count?.total} />
                {DASHBOARD_CUSTOMERS_TYPES.map((type) => (
                  <StatCard key={type.key} id={`txt${section.id}${type.key}`} label={type.label} value={intToText(section.count?.[type.key])} tone={type.tone} muted={!section.count?.[type.key]} />
                ))}
              </Grid>
            }>
              <Skeleton height="lg" />
            </Show>
          </Stack>
        </PrimaryCard>
      ))}
    </Stack>
  )
  //#endregion
}
