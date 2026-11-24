import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/form'
import { NarrowColumn, PageHeader } from '@app/components/layout'
import { Button } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangePassword } from '../hooks/useAccount'
import type { ChangePasswordFormValues } from '../types/Account.types'
import { ACCOUNT_FIELD_LIMITS, changePasswordSchema } from '../validators/Account.validator'

const PAGE_TITLE = 'Change Password'

/** Change the participant's password; the API checks the current password. */
export default function ChangePasswordPage() {
  //#region Hooks
  const navigate = useNavigate()
  const changePassword = useChangePassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: { currentPassword: '', newPassword: '', confirmPassword: '' },
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: ChangePasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await changePassword.mutateAsync(values))
      reset()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ChangePasswordFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <NarrowColumn>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formChangePassword" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtChangePasswordRequiredNote" />
        <FormSection id="sectionChangePassword" title="Password Details">
          <FormGrid>
            <FormTextField control={control} id="txtCurrentPassword" name="currentPassword" label="Current Password" type="password" autoComplete="current-password" autoFocus required placeholder="Enter current password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
            <FormTextField control={control} id="txtNewPassword" name="newPassword" label="New Password" type="password" autoComplete="new-password" required placeholder="Enter new password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
            <FormTextField control={control} id="txtConfirmNewPassword" name="confirmPassword" label="Confirm Password" type="password" autoComplete="new-password" required placeholder="Enter confirm password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
          </FormGrid>
        </FormSection>
        <FormActions>
          <Button id="btnChangePasswordSave" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button id="btnChangePasswordCancel" variant="outline" onClick={() => { void navigate(-1) }}>Cancel</Button>
        </FormActions>
      </Form>
    </NarrowColumn>
  )
  //#endregion
}
