import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Grid, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useOrderSetting, useSaveOrderSetting } from '../../hooks/useStoreOrders'
import type { StoreOrderSettingFormValues } from '../../types/StoreOrders.types'
import { emptyStoreOrderSetting, toOrderSettingFormValues, toOrderSettingInput } from '../../utils/storeOrdersUtils'
import { STORE_ORDER_FIELD_LIMITS, storeOrderSettingSchema } from '../../validators/StoreOrders.validator'
import { InfoTip } from './InfoTip'

export interface OrderSettingsTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Settings feature (118): the settings can be saved. */
  canWrite: boolean
}

/** The Order Settings (feature 118, Admin): whether members can place orders, how long the stock is held, the open orders per member, the items per order, the pickup instructions and, as a second section, the delivery settings (Delivery Enabled, Allow Cash Or Check On Delivery, Delivery Note). Ordering is off until the Admin turns it on. */
export function OrderSettingsTab({ pageTitle, canWrite }: OrderSettingsTabProps) {
  //#region Hooks
  const setting = useOrderSetting(true)
  const save = useSaveOrderSetting()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (setting.data ? toOrderSettingFormValues(setting.data) : undefined), [setting.data])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<StoreOrderSettingFormValues>({ resolver: zodResolver(storeOrderSettingSchema), defaultValues: emptyStoreOrderSetting(), values })
  //#endregion

  //#region Handlers
  const onValid = async (v: StoreOrderSettingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toOrderSettingInput(v)))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreOrderSettingFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); reset(values) }
  //#endregion

  //#region Render
  if (setting.isLoading) return <PageSpinner />
  if (setting.error || !setting.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(setting.error)}</Alert>

  return (
    <Form id="formOrderSetting" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
      <FormRequiredNote id="txtOrderSettingRequiredNote" />
      <PagePanel>
      <Grid cols="2-1" gap={8}>
        <Stack gap={0}>
      <FormSection id="sectionOrderSetting" level="secondary" title="Member Orders" actions={<InfoTip text="Members order and pay online by card, then collect the order at the parish. While ordering is off, members can only browse." />}>
        <FormGrid cols={3}>
          <FormSpan>
            <Row gap={2}><FormSwitch control={control} id="chkOrderingEnabled" name="orderingEnabled" label="Ordering Enabled" /><InfoTip text="Members can keep a cart and place orders. Ordering also needs online payment to be on and ready." /></Row>
          </FormSpan>
          <FormTextField control={control} id="txtOrderReservationHours" name="reservationHours" label="Reservation Hours" required autoFocus placeholder="Enter reservation hours" inputFormat="digits" maxLength={STORE_ORDER_FIELD_LIMITS.hoursDigits} hint="How long the stock is held for an order that is not collected." autoComplete="off" />
          <FormTextField control={control} id="txtOrderMaxOpen" name="maxOpenOrdersPerMember" label="Open Orders Per Member" required placeholder="Enter open orders per member" inputFormat="digits" maxLength={STORE_ORDER_FIELD_LIMITS.openOrdersDigits} autoComplete="off" />
          <FormTextField control={control} id="txtOrderMaxLines" name="maxLinesPerOrder" label="Items Per Order" required placeholder="Enter items per order" inputFormat="digits" maxLength={STORE_ORDER_FIELD_LIMITS.orderLinesDigits} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaOrderPickupInstructions" name="pickupInstructions" label="Pickup Instructions" placeholder="Enter pickup instructions" rows={3} maxLength={STORE_ORDER_FIELD_LIMITS.pickupInstructions} showCount />
          </FormSpan>
        </FormGrid>
      </FormSection>
        </Stack>
        <Stack gap={0}>
      <FormSection id="sectionDeliverySetting" level="secondary" title="Delivery" actions={<InfoTip text="Members can ask for their order to be delivered to an address inside a delivery zone. Delivery is off until you turn it on. The member pays online when they place the order." />}>
        <FormGrid cols={2}>
          <Row gap={2}><FormSwitch control={control} id="chkDeliveryEnabled" name="deliveryEnabled" label="Delivery Enabled" /><InfoTip text="Members can choose Delivery when they place an order." /></Row>
          <FormSpan>
            <FormTextarea control={control} id="txtaDeliveryNote" name="deliveryNote" label="Delivery Note" placeholder="Enter delivery note" rows={3} maxLength={STORE_ORDER_FIELD_LIMITS.deliveryNote} showCount />
          </FormSpan>
        </FormGrid>
      </FormSection>
        </Stack>
      </Grid>
      </PagePanel>
      <Show when={canWrite}>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveOrderSetting" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelOrderSetting" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Show>
    </Form>
  )
  //#endregion
}
