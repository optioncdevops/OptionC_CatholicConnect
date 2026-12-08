import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { KeyRound, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection } from '@app/components/form'
import { FormTextField } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { PASSWORD_HINT } from '@app/utilities/passwordRule'
import { useChangePassword } from '../hooks/usePassword'
import type { ChangePasswordFormValues } from '../types/Password.types'
import { PASSWORD_PATHS, emptyChangePassword, toChangePasswordInput } from '../utils/passwordUtils'
import { PASSWORD_FIELD_LIMITS, changePasswordSchema } from '../validators/Password.validator'

const PAGE_TITLE = 'Change Password'

/** Change password of the signed-in user (legacy `change-password`): the current password, which the API checks, the new one with the policy, and the new one again. */
export default function ChangePasswordPage() {
  //#region Hooks
  const navigate = useNavigate()
  const change = useChangePassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<ChangePasswordFormValues>({ resolver: zodResolver(changePasswordSchema), defaultValues: emptyChangePassword() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ChangePasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await change.mutateAsync(toChangePasswordInput(values)))
      reset(emptyChangePassword())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ChangePasswordFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleCancel = () => { void navigate(PASSWORD_PATHS.home) }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader title={PAGE_TITLE} />
      {/* The standard form page (owner request 2026-12-07, as Survey Settings and Edit Event): one section in the page panel and the Save bar as the panel's footer (centred, Save first and Cancel last, a rule above it). */}
      <Form id="formChangePassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtPasswordRequiredNote" />
        <FormSection id="sectionChangePassword" icon={<Icon as={KeyRound} />} title="Password" description={PASSWORD_HINT}>
          <FormGrid cols={3}>
            <FormTextField id="txtCurrentPassword" control={control} name="currentPassword" label="Current Password" type="password" required autoFocus placeholder="Enter current password" maxLength={PASSWORD_FIELD_LIMITS.passwordMax} autoComplete="current-password" />
            <FormTextField id="txtNewPassword" control={control} name="newPassword" label="New Password" type="password" required placeholder="Enter new password" maxLength={PASSWORD_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Enter confirm password" maxLength={PASSWORD_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
          </FormGrid>
        </FormSection>
        <FormActions>
          <Button id="btnChangePassword" startIcon={<Icon as={KeyRound} />} type="submit" variant="primary" loading={isSubmitting}>Change Password</Button>
          <Button id="btnCancelChangePassword" startIcon={<Icon as={X} />} variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
