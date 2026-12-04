import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useSession } from '@app/stores/sessionStore'
import { useProfileDetails, useProfilePhoto } from '../hooks/useProfile'
import { profileFullName, profileGenderText } from '../utils/profileUtils'
import { ChangePasswordCard } from './partials/ChangePasswordCard'

const PAGE_TITLE = 'Profile'

/**
 * The profile of the signed-in user (legacy `/user-profile`): the photo, name, role and e-mail, the read-only details card (names,
 * gender, phones, address) and the change password form. A user edits the details in User Details; the stored session shows the name,
 * e-mail and role while the details load.
 */
export default function ProfilePage() {
  //#region Hooks
  const stored = useSession((state) => state.user)
  const details = useProfileDetails()
  const photo = useProfilePhoto(details.data?.hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  //#endregion

  //#region Functions
  const profile = details.data
  const name = profile ? profileFullName(profile) : (stored?.name ?? '')
  const email = profile?.email ?? stored?.email ?? ''
  const role = profile?.roleName ?? stored?.role ?? ''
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
            <Avatar name={name || 'User'} src={photoUrl} size="lg" />
            <Stack gap={1}>
              <Text id="txtProfileName" size="md" weight="semibold">{name}</Text>
              <Text id="txtProfileEmail" tone="muted">{email}</Text>
              <Text id="txtProfileRole" tone="muted">{role}</Text>
            </Stack>
          </Row>
        </SecondaryCard>
        <Show when={details.isLoading}>
          <PageSpinner />
        </Show>
        <Show when={profile}>
          <SecondaryCard title="Personal Details">
            <Grid cols={3}>
              <Fact id="txtProfileFirstName" label="First Name" value={profile?.firstName} />
              <Fact id="txtProfileMiddleName" label="Middle Name" value={profile?.middleName} />
              <Fact id="txtProfileLastName" label="Last Name" value={profile?.lastName} />
              <Fact id="txtProfileGender" label="Gender" value={profileGenderText(profile?.gender ?? null)} />
              <Fact id="txtProfileDetailEmail" label="Email" value={profile?.email} />
              <Fact id="txtProfileMobileNumber" label="Mobile Number" value={profile?.cellPhone} />
              <Fact id="txtProfileWorkPhone" label="Work Phone" value={profile?.officePhone} />
              <Fact id="txtProfileHomePhone" label="Home Phone" value={profile?.homePhone} />
              <Fact id="txtProfileAddressLine1" label="Address Line 1" value={profile?.address1} />
              <Fact id="txtProfileAddressLine2" label="Address Line 2" value={profile?.address2} />
              <Fact id="txtProfileCity" label="City" value={profile?.city} />
              <Fact id="txtProfileState" label="State" value={profile?.stateName} />
              <Fact id="txtProfileCountry" label="Country" value={profile?.countryName} />
              <Fact id="txtProfileZipCode" label="Zip Code" value={profile?.zipCode} />
            </Grid>
          </SecondaryCard>
        </Show>
        <ChangePasswordCard pageTitle={PAGE_TITLE} />
      </PagePanel>
    </Stack>
  )
  //#endregion
}
