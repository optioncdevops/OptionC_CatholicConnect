import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useOrganizationProfile } from '../hooks/useOrganizationProfile'
import { OrganizationProfileForm } from './partials/OrganizationProfileForm'

const PAGE_TITLE = 'Organization Profile'

/**
 * Organization Profile: the one profile of the signed-in user's parish (the API pre-fills it from the parish until it is saved the first time).
 * A Read Only role sees the form without Save.
 */
export default function OrganizationProfilePage() {
  //#region Hooks
  const access = useFeatureAccess('/organization-profile')
  const profile = useOrganizationProfile()
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      {profile.isLoading && <PageSpinner />}
      {profile.error && <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>}
      {profile.data && <OrganizationProfileForm profile={profile.data} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />}
    </Stack>
  )
  //#endregion
}
