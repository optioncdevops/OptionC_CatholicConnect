import { LayoutDashboard, UserRound } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Stack, WelcomeBanner } from '@app/components/layout'
import { Button, PrimaryCard, EmptyState, Icon } from '@app/components/ui'

const PAGE_TITLE = 'Dashboard'

/**
 * The landing page of the Parish Acutis app. It shows a welcome banner and a link to the profile only: no counts, charts or other data are read for it. It links to the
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
      <WelcomeBanner description="Choose a page from the menu to get started." />
      <PrimaryCard>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Figures Yet" description="This dashboard shows no figures. Use the menu to open a page, or open your profile." />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
