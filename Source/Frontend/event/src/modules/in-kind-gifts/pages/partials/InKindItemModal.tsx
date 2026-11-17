import { useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateInKindItem, useUpdateInKindItem } from '../../hooks/useInKindGifts'
import type { InKindItem, InKindItemFormValues } from '../../types/InKindGift.types'
import { emptyInKindItem, toInKindItemFormValues, toInKindItemInput } from '../../utils/inKindGiftUtils'
import { INKIND_FIELD_LIMITS, inKindItemSchema } from '../../validators/InKindGift.validator'

export interface InKindItemModalProps {
  eventId: number
  /** The item to edit; `null` for an add. */
  item: InKindItem | null
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  onClose: () => void
}

/**
 * The item dialog, one for an add and an edit: Item Name and Required Quantity (0 = no fixed target). A new item is active. The API checks every
 * rule again (a name already used in the event, the 200-item limit).
 */
export function InKindItemModal({ eventId, item, canChange, pageTitle, onClose }: InKindItemModalProps) {
  //#region Hooks
  const create = useCreateInKindItem()
  const update = useUpdateInKindItem()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<InKindItemFormValues>({
    resolver: zodResolver(inKindItemSchema),
    defaultValues: item ? toInKindItemFormValues(item) : emptyInKindItem(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: InKindItemFormValues) => {
    setFormError(undefined)
    try {
      const input = toInKindItemInput(values)
      notify.result(pageTitle, item
        ? await update.mutateAsync({ eventId, id: item.id, input })
        : await create.mutateAsync({ eventId, input }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<InKindItemFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgInKindItem" open onClose={onClose} title={item ? (canChange ? 'Edit Item' : 'View Item') : 'Add Item'} size="md">
      <Form id="formInKindItem" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtInKindItemRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtInKindItemName" name="name" label="Item Name" required autoFocus placeholder="Enter item name" maxLength={INKIND_FIELD_LIMITS.itemName} disabled={!canChange} />
          <FormTextField
            control={control}
            id="txtInKindRequiredQuantity"
            name="requiredQuantity"
            label="Required Quantity"
            type="number"
            required
            placeholder="Enter required quantity"
            hint="Use 0 when there is no fixed target."
            min={INKIND_FIELD_LIMITS.requiredMin}
            max={INKIND_FIELD_LIMITS.quantityMax}
            step={1}
            disabled={!canChange}
          />
        </FormGrid>
        <FormActions variant="inline">
          <Show when={canChange}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveInKindItem" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelInKindItem" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
