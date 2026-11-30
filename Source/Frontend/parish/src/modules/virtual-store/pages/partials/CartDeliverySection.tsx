import type { Control } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormGrid, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { useMyDeliveryZones } from '../../hooks/useStoreDelivery'
import type { StoreCartFormValues } from '../../types/StoreOrders.types'
import { moneyText } from '../../utils/storeSalesUtils'
import { STORE_DELIVERY_FIELD_LIMITS } from '../../validators/StoreDelivery.validator'

export interface CartDeliverySectionProps {
  control: Control<StoreCartFormValues>
  pageTitle: string
  currency: string | null
  /** The note of the parish about delivery (Order Settings), shown above the address. */
  deliveryNote: string | null
  /** True while the fee for the ZIP code typed is being asked. */
  feeLoading: boolean
  /** The refusal of the fee call (for example no zone covers the ZIP code); undefined when there is none. */
  feeError: unknown
}

/** The delivery part of My Cart: the note of the parish, the zones it delivers to with their fees, the address form, and the state of the fee for the ZIP code (the fee itself is in the order summary). */
export function CartDeliverySection({ control, pageTitle, currency, deliveryNote, feeLoading, feeError }: CartDeliverySectionProps) {
  //#region Hooks
  const zones = useMyDeliveryZones(true)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={deliveryNote}>
        <Alert tone="info" title="Delivery Note">{deliveryNote}</Alert>
      </Show>
      <Show when={zones.isLoading}>
        <Skeleton height="md" />
      </Show>
      <Show when={zones.isError}>
        <Alert tone="warning" title={pageTitle}>{errorMessage(zones.error)}</Alert>
      </Show>
      <Show when={(zones.data?.length ?? 0) > 0}>
        <Alert tone="info" title="Delivery Zones">
          <Stack gap={1}>
            {zones.data?.map((zone) => (
              <Text key={zone.zoneId} id={`txtCartZone${String(zone.zoneId)}`}>
                {`${zone.name} (ZIP ${zone.zipPrefixes}): ${moneyText(zone.fee, currency)}${zone.freeAbove === null ? '' : `, Free Above ${moneyText(zone.freeAbove, currency)}`}`}
              </Text>
            ))}
          </Stack>
        </Alert>
      </Show>
      <FormSection id="sectionCartAddress" title="Delivery Address" description="We copy this address to your order. Changing it later does not change an order you placed.">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtCartRecipientName" name="recipientName" label="Recipient Name" required placeholder="Enter recipient name" maxLength={STORE_DELIVERY_FIELD_LIMITS.recipientName} autoComplete="name" />
          <FormTextField control={control} id="txtCartPhone" name="phone" label="Phone" required placeholder="Enter phone" inputMode="tel" maxLength={STORE_DELIVERY_FIELD_LIMITS.phone} autoComplete="tel" />
          <FormTextField control={control} id="txtCartAddressLine1" name="addressLine1" label="Address Line 1" required placeholder="Enter address line 1" maxLength={STORE_DELIVERY_FIELD_LIMITS.addressLine} autoComplete="address-line1" />
          <FormTextField control={control} id="txtCartAddressLine2" name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={STORE_DELIVERY_FIELD_LIMITS.addressLine} autoComplete="address-line2" />
          <FormTextField control={control} id="txtCartCity" name="city" label="City" required placeholder="Enter city" maxLength={STORE_DELIVERY_FIELD_LIMITS.city} autoComplete="address-level2" />
          <FormTextField control={control} id="txtCartState" name="state" label="State" required placeholder="Enter state" maxLength={STORE_DELIVERY_FIELD_LIMITS.state} autoComplete="address-level1" />
          <FormTextField control={control} id="txtCartZip" name="zip" label="ZIP Code" required placeholder="Enter ZIP code" maxLength={STORE_DELIVERY_FIELD_LIMITS.zip} autoComplete="postal-code" />
          <FormSpan>
            <FormTextarea control={control} id="txtaCartInstructions" name="instructions" label="Delivery Instructions" placeholder="Enter delivery instructions" rows={2} maxLength={STORE_DELIVERY_FIELD_LIMITS.instructions} showCount />
          </FormSpan>
        </FormGrid>
        <Show when={feeLoading}>
          <Skeleton height="md" />
        </Show>
        <Show when={feeError}>
          <Alert tone="warning" title={pageTitle}>{errorMessage(feeError)}</Alert>
        </Show>
      </FormSection>
    </Stack>
  )
  //#endregion
}
