import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateStoreItemQuantity } from '../../hooks/useVirtualStore'
import type { StoreItemRow, StoreQuantityFormValues } from '../../types/VirtualStore.types'
import { STORE_QUANTITY_MODE_OPTIONS, quantityFormValues, toStoreItemQuantityInput } from '../../utils/virtualStoreUtils'
import { STORE_FIELD_LIMITS, STORE_QUANTITY_MODE, storeQuantitySchema } from '../../validators/VirtualStore.validator'

export interface StoreQuantityModalProps {
  /** The item whose quantity changes; null keeps the dialog closed. */
  item: StoreItemRow | null
  pageTitle: string
  onClose: () => void
}

interface StoreQuantityFormProps {
  item: StoreItemRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: set a new number, or add (a minus sign subtracts) an amount, with a reason the history keeps. A refused save stays in the form. */
function StoreQuantityForm({ item, pageTitle, onClose }: StoreQuantityFormProps) {
  //#region Hooks
  const update = useUpdateStoreItemQuantity()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreQuantityFormValues>({ resolver: zodResolver(storeQuantitySchema), defaultValues: quantityFormValues(item) })
  const adjusting = useWatch({ control, name: 'mode' }) === STORE_QUANTITY_MODE.adjust
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreQuantityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toStoreItemQuantityInput(item.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreQuantityFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formStoreQuantity" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRadioGroup control={control} id="rdoStoreQuantityMode" name="mode" legend="Change" options={STORE_QUANTITY_MODE_OPTIONS} inline />
      <FormTextField control={control} id="txtStoreQuantity" name="quantity" label={adjusting ? 'Amount To Add Or Subtract' : 'Quantity Available'} required autoFocus placeholder={adjusting ? 'Enter amount, for example 5 or -2' : 'Enter quantity available'} autoComplete="off" />
      <FormTextField control={control} id="txtStoreQuantityReason" name="reason" label="Reason" placeholder="Enter reason, for example New Delivery" maxLength={STORE_FIELD_LIMITS.reason} autoComplete="off" />
      <FormRequiredNote id="txtStoreQuantityRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveStoreQuantity" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStoreQuantity" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Update Quantity" of one item (the Items grid): the history records the change with its reason and the user. */
export function StoreQuantityModal({ item, pageTitle, onClose }: StoreQuantityModalProps) {
  //#region Render
  return (
    <Modal id="dlgStoreQuantity" open={item !== null} onClose={onClose} title="Update Quantity" description={item?.name}>
      {item ? <StoreQuantityForm key={item.id} item={item} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
