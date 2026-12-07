import { useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormTagInput } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useInviteGroupMembers } from '../../hooks/useGroups'
import type { GroupInviteFormValues } from '../../types/Group.types'
import { GROUP_FIELD_LIMITS, groupInviteSchema } from '../../validators/Group.validator'

interface GroupInviteModalProps {
  groupId: number
  open: boolean
  pageTitle: string
  onClose: () => void
  /** Receives the e-mails the API reported as already invited or joined. */
  onInvited: (alreadyMembers: string[]) => void
}

const EMPTY: GroupInviteFormValues = { emails: [] }

/** The fields of the dialog; mounted only while the dialog is open, so every opening starts empty. */
function GroupInviteForm({ groupId, pageTitle, onClose, onInvited }: Omit<GroupInviteModalProps, 'open'>) {
  //#region Hooks
  const invite = useInviteGroupMembers()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<GroupInviteFormValues>({ resolver: zodResolver(groupInviteSchema), defaultValues: EMPTY })
  //#endregion

  //#region Handlers
  const handleValid = async (values: GroupInviteFormValues) => {
    setFormError(undefined)
    try {
      const result = await invite.mutateAsync({ groupId, emails: values.emails })
      notify.result(pageTitle, result)
      onInvited(result.data.alreadyMembers)
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<GroupInviteFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formGroupInvite" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtInviteRequiredNote" placement="inline" />
      <FormTagInput id="txtInviteEmails" control={control} name="emails" label="Email" required placeholder="Enter email and press Enter" maxTags={GROUP_FIELD_LIMITS.inviteMax} hint="Press Enter or comma after each email address." />
      <FormActions variant="inline">
        <Button id="btnSaveInvite" type="submit" variant="primary" startIcon={<Icon as={Send} />} loading={isSubmitting}>Invite</Button>
        <Button id="btnCancelInvite" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Invite Members (legacy "Add Member" with the e-mail box): an account is invited at once; an e-mail without an account waits as a pending
 * invitation and is linked when it signs up. The invitation mail and the copyable invite link wait for phase 4 (mail is off).
 */
export function GroupInviteModal({ open, onClose, ...rest }: GroupInviteModalProps) {
  return (
    <Modal id="dlgGroupInvite" open={open} onClose={onClose} title="Invite Members" size="md">
      {open && <GroupInviteForm {...rest} onClose={onClose} />}
    </Modal>
  )
}
