import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { HandHeart, Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useExpressMinistryInterest } from '../../hooks/useCommunityDirectory'
import type { CommunityDirectoryMinistry, MinistryInterestFormValues } from '../../types/CommunityDirectory.types'
import { COMMUNITY_DIRECTORY_PAGE_TITLE, ministryInterestTitle, toMinistryInterestInput } from '../../utils/communityDirectoryUtils'
import { MINISTRY_INTEREST_FIELD_LIMITS, ministryInterestSchema } from '../../validators/MinistryInterest.validator'

interface MinistryInterestFormProps {
  ministry: CommunityDirectoryMinistry
  onClose: () => void
}

/** The field of the dialog: an optional note for the leader. A refusal (already sent, already serving) stays in the form; a success closes it with the API's toast. */
function MinistryInterestForm({ ministry, onClose }: MinistryInterestFormProps) {
  //#region Hooks
  const express = useExpressMinistryInterest()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MinistryInterestFormValues>({ resolver: zodResolver(ministryInterestSchema), defaultValues: { note: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: MinistryInterestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(COMMUNITY_DIRECTORY_PAGE_TITLE, await express.mutateAsync(toMinistryInterestInput(ministry, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MinistryInterestFormValues>) => {
    notify.error(COMMUNITY_DIRECTORY_PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formMinistryInterest" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={COMMUNITY_DIRECTORY_PAGE_TITLE}>
      <FormTextarea control={control} id="txtaMinistryInterestNote" name="note" label="Anything To Add?" placeholder="Enter anything to add" rows={3}
        maxLength={MINISTRY_INTEREST_FIELD_LIMITS.note} showCount hint="For example: I'm free on weekday mornings." />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Send} />} id="btnSendMinistryInterest" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMinistryInterest" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface MinistryInterestModalProps {
  /** The ministry or group; null keeps the dialog closed. */
  ministry: CommunityDirectoryMinistry | null
  onClose: () => void
}

/** "Interested In {Name}?": tells the leader, through a portal message, that the signed-in user would like to learn more; the API checks the ministry and the user again. */
export function MinistryInterestModal({ ministry, onClose }: MinistryInterestModalProps) {
  return (
    <Modal id="dlgMinistryInterest" open={ministry !== null} onClose={onClose} title={ministry ? ministryInterestTitle(ministry.name) : ''} icon={<Icon as={HandHeart} />}
      description="We'll let the leader know you'd like to learn more. They'll reach out through portal messages.">
      {ministry !== null && <MinistryInterestForm key={`${String(ministry.kind)}-${String(ministry.id)}`} ministry={ministry} onClose={onClose} />}
    </Modal>
  )
}
