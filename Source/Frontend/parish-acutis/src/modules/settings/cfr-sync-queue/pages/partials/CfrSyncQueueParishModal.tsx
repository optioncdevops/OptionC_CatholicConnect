import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useQueueCfrSyncParish } from '../../hooks/useCfrSyncQueue'
import type { CfrSyncQueueParishFormValues } from '../../types/CfrSyncQueue.types'
import { emptyCfrSyncQueueParish } from '../../utils/cfrSyncQueueUtils'
import { CFR_SYNC_QUEUE_LIMITS, cfrSyncQueueParishSchema } from '../../validators/CfrSyncQueue.validator'

interface CfrSyncQueueParishFormProps {
  pageTitle: string
  onClose: () => void
}

/** The one field of the dialog: the id of the parish to queue. A refused save stays in the form. */
function CfrSyncQueueParishForm({ pageTitle, onClose }: CfrSyncQueueParishFormProps) {
  //#region Hooks
  const queue = useQueueCfrSyncParish()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CfrSyncQueueParishFormValues>({
    resolver: zodResolver(cfrSyncQueueParishSchema),
    defaultValues: emptyCfrSyncQueueParish(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: CfrSyncQueueParishFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await queue.mutateAsync(toPositiveInt(values.parishId) ?? 0))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<CfrSyncQueueParishFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formCfrSyncQueueParish" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField
        id="txtCfrSyncQueueParishId"
        control={control}
        name="parishId"
        label="Parish Id"
        placeholder="Enter parish id"
        required
        maxLength={CFR_SYNC_QUEUE_LIMITS.parishIdMaxLength}
        autoFocus
        autoComplete="off"
      />
      <FormRequiredNote id="txtCfrSyncQueueParishRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveCfrSyncQueueParish" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelCfrSyncQueueParish" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface CfrSyncQueueParishModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Queue Parish": asks for the id of a parish (a mission parish is queued as its main parish) and puts it in the queue. The form is mounted only while the dialog is open, so it always starts empty. */
export function CfrSyncQueueParishModal({ open, pageTitle, onClose }: CfrSyncQueueParishModalProps) {
  //#region Render
  return (
    <Modal id="dlgCfrSyncQueueParish" open={open} onClose={onClose} title="Queue Parish">
      <CfrSyncQueueParishForm pageTitle={pageTitle} onClose={onClose} />
    </Modal>
  )
  //#endregion
}
