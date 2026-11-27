import { Fact, Grid, PageHeader, Stack, PagePanel } from '@app/components/layout'
import { SecondaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { ChangePasswordCard } from './partials/ChangePasswordCard'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile (the account menu's "Profile", the legacy `event-change-password` page): the signed-in account as the token carries it (name, e-mail and role, read only: the
 * administrator keeps them) and the change password card. The legacy page showed the e-mail as the disabled User Name above the three password fields.
 */
export default function ProfilePage() {
  //#region Hooks
  const { user } = useSession()
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <SecondaryCard title="Account">
        <Grid cols={3}>
          <Fact id="txtProfileName" label="Name" value={user?.name ?? '-'} />
          <Fact id="txtProfileEmail" label="User Name" value={user?.email ?? '-'} />
          <Fact id="txtProfileRole" label="Role" value={user?.role ?? '-'} />
        </Grid>
      </SecondaryCard>
      <ChangePasswordCard pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
