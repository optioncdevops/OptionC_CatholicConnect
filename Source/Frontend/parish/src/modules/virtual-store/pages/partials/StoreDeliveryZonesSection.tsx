import { useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, PrimaryCard } from '@app/components/ui'
import { DeliveryZonesTab } from './DeliveryZonesTab'

export interface StoreDeliveryZonesSectionProps {
  pageTitle: string
  /** True with Read/Write on the Store Delivery feature (125): zones can be added, changed and deleted. */
  canWrite: boolean
}

/** The delivery zones of the parish (feature 125) with their Add Zone button, a card of the Store Settings page. The delivery orders are in the one orders grid of the Receipts page. */
export function StoreDeliveryZonesSection({ pageTitle, canWrite }: StoreDeliveryZonesSectionProps) {
  const [addRequest, setAddRequest] = useState(0)
  return (
    <PrimaryCard
      id="cardStoreDeliveryZones"
      title="Delivery Zones"
      actions={(
        <Show when={canWrite}>
          <Button id="btnAddDeliveryZone" startIcon={<Icon as={Plus} />} onClick={() => { setAddRequest((current) => current + 1) }}>Add Zone</Button>
        </Show>
      )}
    >
      <Stack gap={4}>
        <DeliveryZonesTab pageTitle={pageTitle} canWrite={canWrite} addRequest={addRequest} />
      </Stack>
    </PrimaryCard>
  )
}
