import { useNavigate } from 'react-router-dom'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { STORE_PAYMENT_PATHS } from '../utils/storePaymentUtils'
import { STORE_PATHS } from '../utils/virtualStoreUtils'
import { STORE_DELIVERY_PATHS } from '../utils/storeDeliveryUtils'
import { StoreDeliveryZonesSection } from './partials/StoreDeliveryZonesSection'
import { StoreSettingsTab } from './partials/StoreSettingsTab'

const PAGE_TITLE = 'Store Settings'

/**
 * Store Settings (menu feature 118, `/store-settings`, the Administration section of the menu): the store on or off, its name, about text, location, contact and opening hours, and the Online
 * Payment Enabled switch (Store Online Payment right, feature 126). It was a tab of the Parish Store page until 2026-12-04; the Online Payment section with the hold minutes was removed the same day
 * and the MattMoney form is on General Settings.
 */
export default function StoreSettingsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const settingsAccess = useFeatureAccess(STORE_PATHS.settingsRights)
  const paymentsAccess = useFeatureAccess(STORE_PAYMENT_PATHS.rights)
  const deliveryAccess = useFeatureAccess(STORE_DELIVERY_PATHS.rights)
  //#endregion

  //#region Render
  if (!settingsAccess.canRead) return <Alert tone="info" title={PAGE_TITLE}>You do not have access to the store settings.</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnBackToStore" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(STORE_PATHS.list) }}>Back</Button>} />
      <StoreSettingsTab pageTitle={PAGE_TITLE} canWrite={settingsAccess.canWrite} canReadPayments={paymentsAccess.canRead} canWritePayments={paymentsAccess.canWrite} />
      <Show when={deliveryAccess.canRead}>
        <StoreDeliveryZonesSection pageTitle={PAGE_TITLE} canWrite={deliveryAccess.canWrite} />
      </Show>
    </Stack>
  )
  //#endregion
}
