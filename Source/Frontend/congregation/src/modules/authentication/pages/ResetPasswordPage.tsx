import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useResetPassword } from '../hooks/useAuthentication'
import type { ResetPasswordFormValues } from '../types/Authentication.types'
import { AUTHENTICATION_PATHS, emptyResetPassword, resetTokenFromSearch, toResetInput } from '../utils/authenticationUtils'
import { AUTHENTICATION_FIELD_LIMITS, AUTHENTICATION_PASSWORD_HINT, resetPasswordSchema } from '../validators/Authentication.validator'

const PAGE_TITLE = 'Reset Password'

/**
 * Reset Password (the link of the mail, `/reset-password?token=...`, `Authentication/ResetPassword`): the user chooses a new password. The one-time
 * token is read once from the address, kept in memory only and removed from the address bar (replace navigation); it is never logged or stored.
 */
export default function ResetPasswordPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const reset = useResetPassword()
  //#endregion

  //#region States
  const [token] = useState(() => resetTokenFromSearch(location.search))
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ResetPasswordFormValues>({ resolver: zodResolver(resetPasswordSchema), defaultValues: emptyResetPassword() })
  //#endregion

  //#region Effects
  // The token leaves the address bar as soon as it is read.
  useEffect(() => {
    void navigate(AUTHENTICATION_PATHS.reset, { replace: true })
  }, [navigate])
  //#endregion

  //#region Handlers
  const handleValid = async (values: ResetPasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await reset.mutateAsync(toResetInput(token, values)))
      void navigate(AUTHENTICATION_PATHS.login, { replace: true })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ResetPasswordFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Choose a new password for your account">
      <Stack gap={5}>
        <Show when={token === ''}>
          <Alert tone="warning" title={PAGE_TITLE}>This reset link is not complete. Open the link of the email again, or ask for a new one.</Alert>
          <TextLink id="lnkRequestNewLink" to={AUTHENTICATION_PATHS.forgot}>Request A New Link</TextLink>
        </Show>
        <Show when={token !== ''}>
          <Form id="formResetPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormTextField control={control} id="txtNewPassword" name="newPassword" size="lg" label="New Password" type="password" placeholder="Enter new password" autoComplete="new-password" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Lock} />} maxLength={AUTHENTICATION_FIELD_LIMITS.passwordMax} hint={AUTHENTICATION_PASSWORD_HINT} required />
            <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" size="lg" label="Confirm Password" type="password" placeholder="Re-enter new password" autoComplete="new-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={AUTHENTICATION_FIELD_LIMITS.passwordMax} required />
            <FormActions variant="inline">
              <Button id="btnResetPassword" startIcon={<Icon as={Save} />} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
              <Button id="btnCancelResetPassword" startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(AUTHENTICATION_PATHS.login) }}>Cancel</Button>
            </FormActions>
          </Form>
          <Text tone="muted" size="sm">After the reset, sign in with the new password.</Text>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
