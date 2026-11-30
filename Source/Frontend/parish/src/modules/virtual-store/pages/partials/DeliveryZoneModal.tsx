import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDeliveryZone, useSaveDeliveryZone } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryZone, StoreDeliveryZoneFormValues } from '../../types/StoreDelivery.types'
import { emptyStoreDeliveryZone, toDeliveryZoneFormValues, toDeliveryZoneInput } from '../../utils/storeDeliveryUtils'
import { STORE_DELIVERY_FIELD_LIMITS, storeDeliveryZoneSchema } from '../../validators/StoreDelivery.validator'
import { InfoTip } from './InfoTip'

export interface DeliveryZoneModalProps {
  open: boolean
  /** The zone to edit; undefined for an add. */
  zoneId?: number
  pageTitle: string
  onClose: () => void
}

interface DeliveryZoneFormProps {
  zone?: StoreDeliveryZone
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the name, the ZIP prefixes (the longest matching prefix decides the zone), the fee (0 allowed), the amount above which the fee is waived, and Active. A refused save (a prefix or a name already in use) stays in the form. */
function DeliveryZoneForm({ zone, pageTitle, onClose }: DeliveryZoneFormProps) {
  //#region Hooks
  const save = useSaveDeliveryZone()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreDeliveryZoneFormValues>({
    resolver: zodResolver(storeDeliveryZoneSchema),
    defaultValues: zone ? toDeliveryZoneFormValues(zone) : emptyStoreDeliveryZone(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreDeliveryZoneFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toDeliveryZoneInput(values, zone?.zoneId)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreDeliveryZoneFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formDeliveryZone" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtDeliveryZoneName" name="name" label="Zone Name" required autoFocus placeholder="Enter zone name" maxLength={STORE_DELIVERY_FIELD_LIMITS.zoneName} autoComplete="off" />
      <FormTextarea control={control} id="txtaDeliveryZonePrefixes" name="zipPrefixes" label="ZIP Prefixes" required placeholder="Enter ZIP prefixes, separated by commas" rows={2} maxLength={STORE_DELIVERY_FIELD_LIMITS.zipPrefixes} hint="Each prefix is 3 to 10 characters, for example 100, 101, 1020. A prefix can belong to one zone only." showCount />
      <FormTextField control={control} id="txtDeliveryZoneFee" name="fee" label="Delivery Fee" required placeholder="Enter delivery fee" inputMode="decimal" maxLength={STORE_DELIVERY_FIELD_LIMITS.feeText} hint="A flat fee for the zone. 0 means free delivery." autoComplete="off" />
      <FormTextField control={control} id="txtDeliveryZoneFreeAbove" name="freeAbove" label="Free Above" placeholder="Enter amount" inputMode="decimal" maxLength={STORE_DELIVERY_FIELD_LIMITS.feeText} hint="Leave empty for no free delivery. Otherwise the fee is waived when the items cost at least this amount, before tax." autoComplete="off" />
      <Row gap={2}><FormSwitch fieldAligned control={control} id="chkDeliveryZoneActive" name="isActive" label="Active" /><InfoTip text="Turn this off to stop delivering to the zone." /></Row>
      <FormRequiredNote id="txtDeliveryZoneRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveDeliveryZone" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDeliveryZone" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Add Zone" / "Edit Zone": a short form, so a dialog on the Delivery Zones tab (rule F-21). An edit reads the zone again when the dialog opens. */
export function DeliveryZoneModal({ open, zoneId, pageTitle, onClose }: DeliveryZoneModalProps) {
  //#region Hooks
  const zone = useDeliveryZone(open ? zoneId : undefined)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgDeliveryZone" open={open} onClose={onClose} title={zoneId === undefined ? 'Add Zone' : 'Edit Zone'}>
      {open && zoneId !== undefined && zone.isLoading ? <PageSpinner /> : null}
      {open && zoneId !== undefined && zone.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(zone.error)}</Alert> : null}
      {open && (zoneId === undefined || zone.data) ? <DeliveryZoneForm key={zoneId ?? 0} zone={zone.data} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
