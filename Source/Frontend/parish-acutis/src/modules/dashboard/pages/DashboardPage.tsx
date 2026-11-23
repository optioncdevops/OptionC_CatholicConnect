import { LayoutDashboard, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Stack, WelcomeBanner } from '@app/components/layout'
import { Button, PrimaryCard, EmptyState, Icon } from '@app/components/ui'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Parish Acutis app. It has no figures until the backend service has endpoints to read them from. It links to the
 * profile page (`/profile`), because the account menu of the layout is shared code that has no Profile entry.
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Handlers
  const openProfile = () => { void navigate('/profile') }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <WelcomeBanner description="Here's what's happening across your network." />
      <PrimaryCard>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Data Yet" description="The dashboard fills in when the Parish Acutis service has endpoints." />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
