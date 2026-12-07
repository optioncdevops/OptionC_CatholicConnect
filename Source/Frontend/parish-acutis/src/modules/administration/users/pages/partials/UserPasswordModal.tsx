import { useEffect, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useResetUserPassword } from '../../hooks/useUsers'
import type { UserPasswordValues, UserSummary } from '../../types/User.types'
import { USER_FIELD_LIMITS, USER_PASSWORD_HINT, userPasswordSchema } from '../../validators/User.validator'
import { userFullName } from '../../utils/userUtils'

const EMPTY_VALUES: UserPasswordValues = { newPassword: '', confirmPassword: '' }

/** The Change Password dialog of the user grid: an administrator sets a new password (typed twice) for another account and tells the user. */
export default function UserPasswordModal({ user, pageTitle, onClose }: { user: UserSummary | undefined; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const resetPassword = useResetUserPassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<UserPasswordValues>({ resolver: zodResolver(userPasswordSchema), defaultValues: EMPTY_VALUES })
  //#endregion

  //#region Effects
  useEffect(() => {
    if (user) reset(EMPTY_VALUES)
  }, [user, reset])
  //#endregion

  //#region Handlers
  const handleClose = () => {
    setFormError(undefined)
    onClose()
  }

  const handleValid = async (values: UserPasswordValues) => {
    if (!user) return
    setFormError(undefined)
    try {
      notify.result(pageTitle, await resetPassword.mutateAsync({ id: user.userId, newPassword: values.newPassword, confirmPassword: values.confirmPassword }))
      handleClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<UserPasswordValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgChangeUserPassword" open={user !== undefined} onClose={handleClose} title="Change Password" description={user ? userFullName(user) : undefined}>
      <Form id="formChangeUserPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormTextField id="txtUserNewPassword" control={control} name="newPassword" label="New Password" type="password" required autoFocus placeholder="Enter new password" maxLength={USER_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={USER_PASSWORD_HINT} />
        <FormTextField id="txtUserConfirmNewPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter new password" maxLength={USER_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveUserPassword" type="submit" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelUserPassword" variant="outline" onClick={handleClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
