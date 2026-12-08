import { useEffect, useState } from 'react'
import { ThumbsDown, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { Button, Icon, Modal, UnsavedChangesDialog } from '@app/components/ui'
import { useDeclineInvitation } from '../../hooks/useInvitations'
import type { DeclineFormValues, MyInvitationRow } from '../../types/Invitation.types'
import { EMPTY_DECLINE, declineSentence, isConflict, toDeclineInput } from '../../utils/invitationUtils'
import { INVITATION_HINTS, declineSchema } from '../../validators/Invitation.validator'

export interface DeclineInvitationModalProps {
  /** The invitation to answer; null keeps the dialog closed. */
  invitation: MyInvitationRow | null
  pageTitle: string
  onClose: () => void
}

interface DeclineFormProps {
  invitation: MyInvitationRow
  pageTitle: string
  onClose: () => void
  onCancel: () => void
  onDirtyChange: (dirty: boolean) => void
}

/** The sentence and Do Not Invite Me Again From This Employer. A 409 (no longer Pending) shows the API's message and closes; another refusal stays in the dialog. */
function DeclineForm({ invitation, pageTitle, onClose, onCancel, onDirtyChange }: DeclineFormProps) {
  //#region Hooks
  const decline = useDeclineInvitation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<DeclineFormValues>({ resolver: zodResolver(declineSchema), defaultValues: EMPTY_DECLINE })
  //#endregion

  //#region Effects
  useEffect(() => { onDirtyChange(isDirty) }, [isDirty, onDirtyChange])
  //#endregion

  //#region Handlers
  const onValid = async (values: DeclineFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await decline.mutateAsync(toDeclineInput(invitation.id, values)))
      onClose()
    } catch (e) {
      if (isConflict(e)) {
        notify.failure(pageTitle, e)
        onClose()
        return
      }
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Render
  return (
    <Form id="formDeclineInvitation" onSubmit={(e) => { void handleSubmit(onValid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <Text>{declineSentence(invitation)}</Text>
      <FormCheckbox control={control} id="chkBlockEmployer" name="blockEmployer" label="Do Not Invite Me Again From This Employer" hint={INVITATION_HINTS.block} />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={ThumbsDown} />} id="btnConfirmDeclineInvitation" type="submit" variant="primary" loading={isSubmitting}>Not Interested</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDeclineInvitation" variant="outline" onClick={onCancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Not Interested" (PHASE.md JP7 T5, D7-11): the person's answer to a Pending invitation, optionally blocking the employer. Used only by My Invitations. */
export function DeclineInvitationModal({ invitation, pageTitle, onClose }: DeclineInvitationModalProps) {
  //#region States
  const [dirty, setDirty] = useState(false)
  const [asking, setAsking] = useState(false)
  //#endregion

  //#region Handlers
  const close = () => {
    setDirty(false)
    setAsking(false)
    onClose()
  }

  const cancel = () => {
    if (dirty) setAsking(true)
    else close()
  }
  //#endregion

  //#region Render
  return (
    <>
      <Modal id="dlgDeclineInvitation" open={invitation !== null} onClose={cancel} title="Not Interested" description={invitation?.jobTitle}>
        {invitation ? <DeclineForm key={invitation.id} invitation={invitation} pageTitle={pageTitle} onClose={close} onCancel={cancel} onDirtyChange={setDirty} /> : null}
      </Modal>
      <UnsavedChangesDialog id="dlgDiscardDecline" open={asking} onConfirm={close} onCancel={() => { setAsking(false) }} />
    </>
  )
  //#endregion
}
