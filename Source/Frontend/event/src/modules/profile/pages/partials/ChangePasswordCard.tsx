import { useState } from 'react'
import { Check, KeyRound, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormTextField } from '@app/components/form'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, SecondaryCard, Icon } from '@app/components/ui'
import { toLoginResult } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useChangePassword } from '../../hooks/useProfile'
import type { ChangePasswordFormValues } from '../../types/Profile.types'
import { emptyChangePassword } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, changePasswordSchema, passwordRuleChecks } from '../../validators/Profile.validator'

interface ChangePasswordCardProps {
  /** The title of the page: the title of every toast and of the refused-save alert (rule F-11). */
  pageTitle: string
}

/** The change password card of My Profile (the legacy card and its duplicate `change-password` page): the current password, the new one with the policy, and the new one again. */
export function ChangePasswordCard({ pageTitle }: ChangePasswordCardProps) {
  //#region Hooks
  const change = useChangePassword()
  const navigate = useNavigate()
  const login = useSession((state) => state.login)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<ChangePasswordFormValues>({
    resolver: zodResolver(changePasswordSchema),
    defaultValues: emptyChangePassword(),
  })
  const newPassword = useWatch({ control, name: 'newPassword' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ChangePasswordFormValues) => {
    setFormError(undefined)
    try {
      const result = await change.mutateAsync(values)
      // The change ended the other sessions of the user (QA D71): the answer holds the fresh session and token of this one.
      if (result.data?.token) {
        const session = toLoginResult(result.data)
        login(session.token, session.user, session.roles, session.menu)
      }
      notify.result(pageTitle, result)
      reset(emptyChangePassword())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ChangePasswordFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => {
    setFormError(undefined)
    reset(emptyChangePassword())
    void navigate('/')
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard title="Change Password">
      <Form id="formChangePassword" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtPasswordRequiredNote" placement="inline" />
        <FormGrid cols={3}>
          <FormTextField id="txtCurrentPassword" control={control} name="currentPassword" label="Current Password" type="password" required placeholder="Enter current password" maxLength={PROFILE_FIELD_LIMITS.passwordMax} autoComplete="current-password" />
          <FormTextField id="txtNewPassword" control={control} name="newPassword" label="New Password" type="password" required placeholder="Enter new password" maxLength={PROFILE_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
          <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter new password" maxLength={PROFILE_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
        </FormGrid>
        <Show when={newPassword !== ''}>
          <Stack gap={1}>
            {passwordRuleChecks(newPassword).map((rule) => (
              <Row key={rule.id} gap={2}>
                <Icon as={rule.met ? Check : X} size="sm" />
                <Text id={`txtPasswordRule${rule.id}`} size="sm" tone={rule.met ? 'success' : 'muted'}>{rule.text}</Text>
              </Row>
            ))}
          </Stack>
        </Show>
        <FormActions variant="centered">
          <Button startIcon={<Icon as={KeyRound} />} id="btnChangePassword" type="submit" variant="primary" loading={isSubmitting}>Change Password</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelPassword" variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </SecondaryCard>
  )
  //#endregion
}
