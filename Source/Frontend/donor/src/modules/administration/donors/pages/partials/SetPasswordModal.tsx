import { useState } from 'react'
import { KeyRound, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { PASSWORD_HINT } from '@app/utilities/passwordRule'
import { useSetDonorPassword } from '../../hooks/useDonors'
import type { DonorPasswordFormValues } from '../../types/Donor.types'
import { DONOR_FIELD_LIMITS, donorPasswordSchema } from '../../validators/Donor.validator'

interface SetPasswordModalProps {
  donorId: number
  open: boolean
  pageTitle: string
  onClose: () => void
}

const EMPTY: DonorPasswordFormValues = { newPassword: '', confirmPassword: '' }

/** The fields of the dialog; mounted only while the dialog is open, so every opening starts empty. */
function SetPasswordForm({ donorId, pageTitle, onClose }: Omit<SetPasswordModalProps, 'open'>) {
  const setPassword = useSetDonorPassword()
  const [formError, setFormError] = useState<string>()
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<DonorPasswordFormValues>({ resolver: zodResolver(donorPasswordSchema), defaultValues: EMPTY })

  const handleValid = async (values: DonorPasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await setPassword.mutateAsync({ donorId, newPassword: values.newPassword }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DonorPasswordFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  return (
    <Form id="formSetPassword" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtSetPasswordRequiredNote" placement="inline" />
      <FormTextField id="txtNewPassword" control={control} name="newPassword" label="New Password" type="password" required autoFocus placeholder="Enter new password" maxLength={DONOR_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={PASSWORD_HINT} />
      <FormTextField id="txtConfirmNewPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Enter confirm password" maxLength={DONOR_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
      <FormActions variant="inline">
        <Button id="btnSaveSetPassword" type="submit" variant="primary" startIcon={<Icon as={KeyRound} />} loading={isSubmitting}>Save</Button>
        <Button id="btnCancelSetPassword" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
}

/**
 * Set Password (owner decision 2026-11-16): the Admin types a donor's password, for an imported donor who has none or one who forgot it while
 * mail is off. The API refuses it for an Admin row.
 */
export function SetPasswordModal({ open, onClose, ...rest }: SetPasswordModalProps) {
  return (
    <Modal id="dlgSetPassword" open={open} onClose={onClose} title="Set Password" size="md">
      {open && <SetPasswordForm {...rest} onClose={onClose} />}
    </Modal>
  )
}
