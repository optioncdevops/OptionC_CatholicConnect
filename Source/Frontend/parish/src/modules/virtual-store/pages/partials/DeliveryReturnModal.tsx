import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useReturnDeliveryToParish } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryReturnFormValues } from '../../types/StoreDelivery.types'
import type { StoreOrderLine } from '../../types/StoreOrders.types'
import { emptyStoreDeliveryReturn, toDeliveryReturnInput } from '../../utils/storeDeliveryUtils'
import { STORE_DELIVERY_FIELD_LIMITS, storeDeliveryReturnSchema } from '../../validators/StoreDelivery.validator'

export interface DeliveryReturnTarget {
  orderId: number
  orderNumber: string
  lines: StoreOrderLine[]
}

export interface DeliveryReturnModalProps {
  /** The order coming back to the parish; null keeps the dialog closed. */
  order: DeliveryReturnTarget | null
  pageTitle: string
  onClose: () => void
}

interface DeliveryReturnFormProps {
  order: DeliveryReturnTarget
  pageTitle: string
  onClose: () => void
}

/** The items that came back damaged (they are not put back in the stock) and the note, which is required once an item is damaged. */
function DeliveryReturnForm({ order, pageTitle, onClose }: DeliveryReturnFormProps) {
  //#region Hooks
  const returnToParish = useReturnDeliveryToParish()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreDeliveryReturnFormValues>({ resolver: zodResolver(storeDeliveryReturnSchema), defaultValues: emptyStoreDeliveryReturn() })
  const itemOptions = useMemo(() => order.lines.map((line) => ({ value: String(line.itemId), label: `${line.itemCode ? `${line.itemCode} - ` : ''}${line.itemName} (${String(line.quantity)})` })), [order.lines])
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreDeliveryReturnFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await returnToParish.mutateAsync(toDeliveryReturnInput(order.orderId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreDeliveryReturnFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formDeliveryReturn" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Text id="txtDeliveryReturnHint" tone="muted">Every item goes back into the stock except the ones marked damaged.</Text>
      <FormCheckboxGroup control={control} id="chkDeliveryReturnDamaged" name="damagedItemIds" legend="Damaged Items" options={itemOptions} />
      <FormTextarea control={control} id="txtaDeliveryReturnNote" name="note" label="Note" placeholder="Enter note" rows={2} maxLength={STORE_DELIVERY_FIELD_LIMITS.note} showCount />
      <FormRequiredNote id="txtDeliveryReturnRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveDeliveryReturn" type="submit" variant="primary" loading={isSubmitting}>Return To Parish</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDeliveryReturn" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Return To Parish": the quantities of the order go back to the stock, except the damaged items. */
export function DeliveryReturnModal({ order, pageTitle, onClose }: DeliveryReturnModalProps) {
  //#region Render
  return (
    <Modal id="dlgDeliveryReturn" open={order !== null} onClose={onClose} title="Return To Parish" description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <DeliveryReturnForm key={order.orderId} order={order} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
