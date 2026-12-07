import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, SecondaryCard, Skeleton } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useProfileDetails } from '../hooks/useProfile'
import { congregationTypeText, profileFullName } from '../utils/profileUtils'
import { ChangePasswordCard } from './partials/ChangePasswordCard'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile of the signed-in congregation user: name, e-mail and role, the congregation, province and house the account is scoped to (read only; a Provincial
 * edits the Local Superiors on Users) and the change password form. The stored session shows the name, e-mail and role while the details load.
 */
export default function ProfilePage() {
  //#region Hooks
  const stored = useSession((state) => state.user)
  const details = useProfileDetails()
  //#endregion

  //#region Functions
  const profile = details.data
  const name = profile ? profileFullName(profile) : (stored?.name ?? '')
  const email = profile?.email ?? stored?.email ?? ''
  const role = stored?.role ?? ''
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
        <Show when={details.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(details.error)}</Alert>
        </Show>
        <SecondaryCard title="Account Information">
          <Row gap={4} wrap>
            <Avatar name={name || 'User'} size="lg" />
            <Stack gap={1}>
              <Text id="txtProfileName" size="md" weight="semibold">{name}</Text>
              <Text id="txtProfileEmail" tone="muted">{email}</Text>
              <Text id="txtProfileRole" tone="muted">{role}</Text>
            </Stack>
          </Row>
        </SecondaryCard>
        <Show when={details.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={profile}>
          <SecondaryCard title="Congregation Details">
            <Grid cols={3}>
              <Fact id="txtProfileFirstName" label="First Name" value={profile?.firstName} />
              <Fact id="txtProfileLastName" label="Last Name" value={profile?.lastName} />
              <Fact id="txtProfileRoleName" label="Role" value={role} />
              <Fact id="txtProfileCongregation" label="Congregation" value={profile?.congregationName} />
              <Fact id="txtProfileCongregationType" label="Congregation Type" value={congregationTypeText(profile?.congregationType)} />
              <Fact id="txtProfileProvince" label="Province" value={profile?.provinceName} />
              <Fact id="txtProfileHouse" label="House" value={profile?.houseName} />
            </Grid>
          </SecondaryCard>
        </Show>
        <ChangePasswordCard pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
