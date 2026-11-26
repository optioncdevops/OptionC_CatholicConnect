import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { STORE_PATHS } from '../utils/virtualStoreUtils'
import { StoreSettingsTab } from './partials/StoreSettingsTab'

const PAGE_TITLE = 'Store Settings'

/**
 * Store Settings (`/store-settings`, the right of feature 118, the Admin by default): the store on or off, its name, location, contact and opening hours, the temporary notice,
 * and what the members see. It opens from the Quick Actions of the Virtual Store page. Read Only on the feature shows the form without Save; no right sends the person back.
 */
export default function StoreSettingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(STORE_PATHS.settingsRights)
  //#endregion

  //#region Render
  if (!access.canRead) return <Navigate to={STORE_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnBackToVirtualStore" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(STORE_PATHS.list) }}>Back To Store</Button>} />
      <StoreSettingsTab pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
