import { useEffect, useState } from 'react'
import { KeyRound, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useResetCongregationUserPassword } from '../../hooks/useCongregationUsers'
import type { CongregationUserPasswordValues, CongregationUserSummary } from '../../types/CongregationUser.types'
import { CONGREGATION_USER_LIMITS, congregationUserPasswordSchema } from '../../validators/CongregationUser.validator'

const EMPTY_VALUES: CongregationUserPasswordValues = { newPassword: '', confirmPassword: '' }

/** The Reset Password dialog of the Users tab: the administrator sets a new password of a portal account (typed twice) and tells the user; earlier reset links stop working. */
export default function CongregationUserPasswordModal({ congregationId, user, pageTitle, onClose }: { congregationId: number; user: CongregationUserSummary | undefined; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const resetPassword = useResetCongregationUserPassword(congregationId)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<CongregationUserPasswordValues>({ resolver: zodResolver(congregationUserPasswordSchema), defaultValues: EMPTY_VALUES })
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

  const handleValid = async (values: CongregationUserPasswordValues) => {
    if (!user) return
    setFormError(undefined)
    try {
      notify.result(pageTitle, await resetPassword.mutateAsync({ id: user.id, newPassword: values.newPassword, confirmPassword: values.confirmPassword }))
      handleClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationUserPasswordValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCongregationUserPassword" open={user !== undefined} onClose={handleClose} title="Reset Password">
      <Form id="formCongregationUserPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormTextField id="txtUserNewPassword" control={control} name="newPassword" label="New Password" type="password" required autoFocus placeholder="Enter new password" maxLength={CONGREGATION_USER_LIMITS.passwordMax} autoComplete="new-password" hint="8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character." />
        <FormTextField id="txtUserConfirmNewPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter new password" maxLength={CONGREGATION_USER_LIMITS.passwordMax} autoComplete="new-password" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={KeyRound} />} id="btnConfirmResetPassword" type="submit" loading={isSubmitting}>Reset Password</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelResetPassword" variant="outline" onClick={handleClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
