import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Row } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangeEmail } from '../../hooks/useProfile'
import type { ChangeEmailFormValues } from '../../types/Profile.types'
import { PROFILE_FIELD_LIMITS, changeEmailSchema } from '../../validators/Profile.validator'

interface ChangeEmailFormProps {
  currentEmail: string
  pageTitle: string
  onClose: () => void
}

/** The new sign-in email and the current password; a refused save (wrong password, email in use) stays in the form with the API's text. */
function ChangeEmailForm({ currentEmail, pageTitle, onClose }: ChangeEmailFormProps) {
  //#region Hooks
  const change = useChangeEmail()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ChangeEmailFormValues>({ resolver: zodResolver(changeEmailSchema), defaultValues: { email: currentEmail, currentPassword: '' } })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ChangeEmailFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await change.mutateAsync({ email: values.email.trim(), currentPassword: values.currentPassword }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ChangeEmailFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formChangeEmail" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Alert tone="info" title="This Is Your Sign-In Email">After the change, sign in with the new email. Other Catholic Connect apps get it within a few minutes.</Alert>
      <FormRequiredNote id="txtChangeEmailRequiredNote" placement="inline" />
      <FormGrid cols={1}>
        <FormTextField id="txtNewEmail" control={control} name="email" label="New Email" type="email" required autoFocus maxLength={PROFILE_FIELD_LIMITS.email} placeholder="Enter new email" />
        <FormTextField id="txtChangeEmailPassword" control={control} name="currentPassword" label="Current Password" type="password" required maxLength={PROFILE_FIELD_LIMITS.passwordMax} placeholder="Enter current password" />
      </FormGrid>
      <Row justify="center" gap={2}>
        <Button startIcon={<Icon as={Save} />} id="btnSaveEmail" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelEmail" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </Row>
    </Form>
  )
  //#endregion
}

export interface ChangeEmailModalProps {
  currentEmail: string
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Change Email": the signed-in user changes their own sign-in email, proving it with the current password. */
export function ChangeEmailModal({ currentEmail, open, pageTitle, onClose }: ChangeEmailModalProps) {
  //#region Render
  return (
    <Modal id="dlgChangeEmail" open={open} onClose={onClose} title="Change Email" size="md">
      {open && <ChangeEmailForm currentEmail={currentEmail} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
