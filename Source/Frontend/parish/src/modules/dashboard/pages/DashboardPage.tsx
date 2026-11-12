import { LayoutDashboard, UserRound } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Stack, WelcomeBanner } from '@app/components/layout'
import { Button, Card, EmptyState, Icon } from '@app/components/ui'

const PAGE_TITLE = 'Dashboard'

/**
 * The dashboard of the Parish app. It has no figures until the parish dashboard of migration phase 13 brings them from the API (the prototype
 * figures were removed with the prototype parishes module). It links to the profile page (`/profile`), because the account menu of the layout
 * is shared code that has no Profile entry.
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
      <WelcomeBanner description="Here's what's happening across your parish." />
      <PageHeader
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <Card>
        <EmptyState icon={<Icon as={LayoutDashboard} size="lg" />} title="No Data Yet" description="The dashboard fills in with the parish figures of a later migration phase." />
      </Card>
    </Stack>
  )
  //#endregion
}
