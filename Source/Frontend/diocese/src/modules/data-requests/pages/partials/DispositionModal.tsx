import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Check, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveDisposition } from '../../hooks/useDataRequests'
import type { DispositionFormValues, DispositionTarget } from '../../types/DataRequest.types'
import { DATA_REQUEST_TITLE, toDispositionInput } from '../../utils/dataRequestUtils'
import { DATA_REQUEST_FIELD_LIMITS, DISPOSITION_TYPES, dispositionSchema } from '../../validators/DataRequest.validator'

interface DispositionFormProps {
  target: DispositionTarget
  onClose: () => void
}

/** The comment of the decision and the Accept / Reject button. A refused save stays in the form. */
function DispositionForm({ target, onClose }: DispositionFormProps) {
  //#region Hooks
  const save = useSaveDisposition()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<DispositionFormValues>({ resolver: zodResolver(dispositionSchema), defaultValues: { comment: '' } })
  const isAccept = target.dispositionTypeId === DISPOSITION_TYPES.accepted
  //#endregion

  //#region Handlers
  const onValid = async (values: DispositionFormValues) => {
    setFormError(undefined)
    try {
      notify.result(DATA_REQUEST_TITLE, await save.mutateAsync(toDispositionInput(target.submissionId, target.dispositionTypeId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<DispositionFormValues>) => {
    notify.error(DATA_REQUEST_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formDisposition" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={DATA_REQUEST_TITLE}>
      <Text id="txtDispositionSchool" weight="medium">{target.schoolName}</Text>
      <FormTextarea id="txtaDispositionComment" control={control} name="comment" label="Comment" placeholder="Enter comment" rows={3} maxLength={DATA_REQUEST_FIELD_LIMITS.dispositionComment} showCount />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={isAccept ? Check : X} />} id="btnSaveDisposition" type="submit" variant={isAccept ? 'success' : 'danger'} loading={isSubmitting}>{isAccept ? 'Accept' : 'Reject'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDisposition" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface DispositionModalProps {
  /** The submission to decide on, or `null` while the dialog is closed. */
  target: DispositionTarget | null
  onClose: () => void
}

/** "Accept Submission" / "Reject Submission": the decision on one school's submission, with an optional comment (legacy column 100). */
export function DispositionModal({ target, onClose }: DispositionModalProps) {
  //#region Render
  return (
    <Modal id="dlgDisposition" open={target !== null} onClose={onClose} title={target?.dispositionTypeId === DISPOSITION_TYPES.accepted ? 'Accept Submission' : 'Reject Submission'}>
      {target ? <DispositionForm key={`${String(target.submissionId)}-${String(target.dispositionTypeId)}`} target={target} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
