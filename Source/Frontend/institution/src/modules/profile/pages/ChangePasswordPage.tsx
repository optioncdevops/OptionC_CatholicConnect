import { useState } from 'react'
import { KeyRound, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangePassword } from '../hooks/useProfile'
import type { ChangePasswordFormValues } from '../types/Profile.types'
import { emptyChangePassword } from '../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, PROFILE_PASSWORD_HINT, changePasswordSchema } from '../validators/Profile.validator'

const PAGE_TITLE = 'Change Password'

/**
 * Change Password of the signed-in institution user (IN20, `Authentication/ChangePassword`): the current password, the new one with the policy, and the new
 * one again. A wrong current password is refused with the API's message in the form; a change ends in a toast with the API's message.
 */
export default function ChangePasswordPage() {
  //#region Hooks
  const change = useChangePassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: emptyChangePassword(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ChangePasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await change.mutateAsync(values))
      reset(emptyChangePassword())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ChangePasswordFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => {
    setFormError(undefined)
    reset(emptyChangePassword())
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formChangePassword" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPassword" title="Password" description={PROFILE_PASSWORD_HINT}>
          <FormGrid cols={3}>
            <FormTextField id="txtCurrentPassword" control={control} name="currentPassword" label="Current Password" type="password" required autoFocus placeholder="Enter current password" maxLength={PROFILE_FIELD_LIMITS.passwordMax} autoComplete="current-password" />
            <FormTextField id="txtNewPassword" control={control} name="newPassword" label="New Password" type="password" required placeholder="Enter new password" maxLength={PROFILE_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Enter confirm password" maxLength={PROFILE_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
          </FormGrid>
        </FormSection>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={KeyRound} />} id="btnChangePassword" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelPassword" variant="outline" onClick={handleCancel} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
