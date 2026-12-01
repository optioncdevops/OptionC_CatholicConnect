import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { KeyRound, Save, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSection, FormTextField } from '@app/components/formControls'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangePassword } from '../../hooks/useMyProfile'
import type { ChangePasswordValues } from '../../types/MyProfile.types'
import { EMPTY_PASSWORD_VALUES } from '../../utils/myProfileUtils'
import { MY_PROFILE_FIELD_LIMITS, changePasswordSchema } from '../../validators/MyProfile.validator'

const TITLE = 'Change Password'

/** Change Password: the current password, the new one and its confirmation; Save changes it, Cancel clears the fields. */
export function ChangePasswordForm() {
  //#region Hooks
  const change = useChangePassword()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty } } = useForm<ChangePasswordValues>({ resolver: zodResolver(changePasswordSchema), mode: 'onBlur', defaultValues: EMPTY_PASSWORD_VALUES })
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    change.mutate(values.currentPassword, {
      onSuccess: (result) => { notify.result(TITLE, result); reset(EMPTY_PASSWORD_VALUES) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error(TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Form id="formChangePassword" onSubmit={(e) => { void submit(e) }} dirty={isDirty} submitting={change.isPending}>
      <FormSection id="sectionChangePassword" title={TITLE} icon={<Icon as={KeyRound} />} description="At least 8 characters with a letter and a number.">
        <FormGrid cols={3}>
          <FormTextField control={control} id="txtCurrentPassword" name="currentPassword" label="Current Password" type="password" placeholder="Enter current password" autoComplete="current-password" maxLength={MY_PROFILE_FIELD_LIMITS.password} required />
          <FormTextField control={control} id="txtNewPassword" name="newPassword" label="New Password" type="password" placeholder="Enter new password" autoComplete="new-password" maxLength={MY_PROFILE_FIELD_LIMITS.password} required />
          <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" placeholder="Enter confirm password" autoComplete="new-password" maxLength={MY_PROFILE_FIELD_LIMITS.password} required />
        </FormGrid>
      </FormSection>
      <FormActions variant="inline">
        <Button id="btnSavePassword" type="submit" startIcon={<Icon as={Save} />} loading={change.isPending}>Save</Button>
        <Button id="btnCancelPassword" variant="outline" startIcon={<Icon as={X} />} onClick={() => { reset(EMPTY_PASSWORD_VALUES) }}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
