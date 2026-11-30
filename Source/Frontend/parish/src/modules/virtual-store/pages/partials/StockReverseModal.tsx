import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useReverseMovement } from '../../hooks/useVirtualStore'
import type { StoreReversalFormValues, StoreStockMovement } from '../../types/VirtualStore.types'
import { STORE_MOVEMENT_TYPE_LABEL, newSubmissionKey, toReversalInput } from '../../utils/storeInventoryUtils'
import { STORE_FIELD_LIMITS, storeReversalSchema } from '../../validators/VirtualStore.validator'

export interface StockReverseModalProps {
  /** The movement to reverse; null keeps the dialog closed. */
  movement: StoreStockMovement | null
  pageTitle: string
  onClose: () => void
}

interface StockReverseFormProps {
  movement: StoreStockMovement
  pageTitle: string
  onClose: () => void
}

/** The reason of the reversal. A refused save (for example a reversal that would leave less than 0) stays in the form. */
function StockReverseForm({ movement, pageTitle, onClose }: StockReverseFormProps) {
  //#region Hooks
  const reverse = useReverseMovement()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey] = useState(newSubmissionKey)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreReversalFormValues>({ resolver: zodResolver(storeReversalSchema), defaultValues: { reason: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreReversalFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await reverse.mutateAsync(toReversalInput(movement.id, values, submissionKey)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreReversalFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formStockReverse" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtStockReverseReason" name="reason" label="Reason" required autoFocus placeholder="Enter reason, for example Entered By Mistake" maxLength={STORE_FIELD_LIMITS.stockReason} autoComplete="off" />
      <FormRequiredNote id="txtStockReverseRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveStockReverse" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStockReverse" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Reverse Movement": a posted movement is never deleted or edited; a correction is a new movement that undoes it, linked to it, with a reason. */
export function StockReverseModal({ movement, pageTitle, onClose }: StockReverseModalProps) {
  //#region Render
  return (
    <Modal
      id="dlgStockReverse"
      open={movement !== null}
      onClose={onClose}
      title="Reverse Movement"
      description={movement ? `${STORE_MOVEMENT_TYPE_LABEL[movement.movementType] ?? 'Movement'} Of ${movement.itemName} (${String(movement.quantityChange)})` : undefined}
    >
      {movement ? <StockReverseForm key={movement.id} movement={movement} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
