import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateInKindGift, useUpdateInKindGift } from '../../hooks/useInKindGifts'
import type { InKindGift, InKindGiftFormValues } from '../../types/InKindGift.types'
import { emptyInKindGift, toInKindGiftFormValues, toInKindGiftInput } from '../../utils/inKindGiftUtils'
import { INKIND_FIELD_LIMITS, inKindGiftSchema } from '../../validators/InKindGift.validator'

export interface InKindGiftModalProps {
  eventId: number
  itemId: number
  /** The gift to edit; `null` for an add. */
  gift: InKindGift | null
  /** The current date in the event's time zone: the latest date of a gift. */
  today: string
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  onClose: () => void
}

/**
 * The gift dialog, one for an add and an edit: Donor Name, Role (optional), Quantity and Gift Date (not after today in the event's time zone). The
 * API checks every rule again (a new gift for an inactive item is refused).
 */
export function InKindGiftModal({ eventId, itemId, gift, today, canChange, pageTitle, onClose }: InKindGiftModalProps) {
  //#region Hooks
  const create = useCreateInKindGift()
  const update = useUpdateInKindGift()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<InKindGiftFormValues>({
    resolver: zodResolver(inKindGiftSchema),
    defaultValues: gift ? toInKindGiftFormValues(gift) : emptyInKindGift(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: InKindGiftFormValues) => {
    setFormError(undefined)
    try {
      const input = toInKindGiftInput(values)
      notify.result(pageTitle, gift
        ? await update.mutateAsync({ eventId, id: gift.id, input })
        : await create.mutateAsync({ eventId, itemId, input }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<InKindGiftFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgInKindGift" open onClose={onClose} title={gift ? (canChange ? 'Edit Gift' : 'View Gift') : 'Add Gift'} size="md">
      <Form id="formInKindGift" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtInKindGiftRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtInKindGiftDonorName" name="donorName" label="Donor Name" required autoFocus placeholder="Enter donor name" maxLength={INKIND_FIELD_LIMITS.donorName} disabled={!canChange} />
          <FormTextField control={control} id="txtInKindGiftDonorRole" name="donorRole" label="Role" placeholder="Enter role" maxLength={INKIND_FIELD_LIMITS.donorRole} disabled={!canChange} />
          <FormTextField
            control={control}
            id="txtInKindGiftQuantity"
            name="quantity"
            label="Quantity"
            type="number"
            required
            placeholder="Enter quantity"
            min={INKIND_FIELD_LIMITS.quantityMin}
            max={INKIND_FIELD_LIMITS.quantityMax}
            step={1}
            disabled={!canChange}
          />
          <FormTextField control={control} id="dtpInKindGiftDate" name="giftDate" label="Gift Date" type="date" required placeholder="Select gift date" max={today} disabled={!canChange} />
        </FormGrid>
        <FormActions variant="inline">
          <Show when={canChange}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveInKindGift" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelInKindGift" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
