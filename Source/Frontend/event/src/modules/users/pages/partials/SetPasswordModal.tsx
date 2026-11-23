import { useState } from 'react'
import { Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/form'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSetUserPassword } from '../../hooks/useUsers'
import type { StaffUser, UserPasswordFormValues } from '../../types/User.types'
import { userName } from '../../utils/userUtils'
import { USER_FIELD_LIMITS, passwordSchema } from '../../validators/User.validator'

export interface SetPasswordModalProps {
  /** The user whose password is set. */
  user: StaffUser
  /** The title of the page: the title of the toast and of the error alert (rule F-11). */
  pageTitle: string
  /** Closes the dialog (after a save, or Cancel). */
  onClose: () => void
}

/** The fields of the dialog: the new password and its confirmation. A refused save stays in the form; the password is never shown again. */
function SetPasswordForm({ user, pageTitle, onClose }: SetPasswordModalProps) {
  //#region Hooks
  const setPassword = useSetUserPassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<UserPasswordFormValues>({
    resolver: zodResolver(passwordSchema),
    defaultValues: { password: '', confirmPassword: '' },
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: UserPasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await setPassword.mutateAsync({ id: user.userId, input: { password: values.password } }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<UserPasswordFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formUserPassword" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtUserPasswordRequiredNote" placement="inline" />
      <FormTextField control={control} id="txtSetPassword" name="password" label="New Password" type="password" required autoFocus autoComplete="new-password" placeholder="Enter new password" hint={`For ${userName(user)}: 8 to 40 characters with upper and lower case, a digit and a special character.`} maxLength={USER_FIELD_LIMITS.passwordMax} />
      <FormTextField control={control} id="txtSetPasswordConfirm" name="confirmPassword" label="Confirm Password" type="password" required autoComplete="new-password" placeholder="Enter password again" maxLength={USER_FIELD_LIMITS.passwordMax} />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveUserPassword" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelUserPassword" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Set Password" dialog of one user of the list. */
export function SetPasswordModal({ user, pageTitle, onClose }: SetPasswordModalProps) {
  return (
    <Modal id="dlgSetUserPassword" open onClose={onClose} title="Set Password">
      <SetPasswordForm user={user} pageTitle={pageTitle} onClose={onClose} />
    </Modal>
  )
}
