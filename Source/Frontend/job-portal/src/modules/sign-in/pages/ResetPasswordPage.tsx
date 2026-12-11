import { useEffect, useRef, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { Lock, Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useResetPassword } from '../hooks/useSignIn'
import type { ResetPasswordFormValues } from '../types/SignIn.types'
import { SIGN_IN_PATHS, emptyResetPassword, resetTokenFromHash, toResetPasswordInput } from '../utils/signInUtils'
import { NEW_PASSWORD_HINT, SIGN_IN_FIELD_LIMITS, SIGN_IN_MESSAGES, resetPasswordSchema } from '../validators/SignIn.validator'

const PAGE_TITLE = 'Reset Password'

/**
 * Reset Password (JP0b, the link of the mail `/reset-password#token=...`): the person chooses a new password. It is the password of the parish site too
 * (one account, one password), and the page says so. The one-time token is read once from the address, kept in memory only and removed from the address
 * bar and the history (replace navigation, as the parish `AutoLoginPage` does with its transfer id); it is never logged or stored. Every refusal (an
 * invalid, used or expired link) shows the API's message unchanged.
 */
export default function ResetPasswordPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const resetPassword = useResetPassword()
  //#endregion

  //#region States
  const [token] = useState(() => resetTokenFromHash(location.hash))
  const [formError, setFormError] = useState<string>()
  const [answer, setAnswer] = useState<string>()
  const cleaned = useRef(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<ResetPasswordFormValues>({ resolver: zodResolver(resetPasswordSchema), defaultValues: emptyResetPassword() })
  //#endregion

  //#region Effects
  // The token leaves the address bar and the history as soon as it is read.
  useEffect(() => {
    if (cleaned.current) return
    cleaned.current = true
    void navigate(SIGN_IN_PATHS.resetPassword, { replace: true })
  }, [navigate])
  //#endregion

  //#region Handlers
  const handleValid = async (values: ResetPasswordFormValues) => {
    setFormError(undefined)
    try {
      const result = await resetPassword.mutateAsync(toResetPasswordInput(token, values))
      reset(emptyResetPassword())
      notify.result(PAGE_TITLE, result)
      setAnswer(result.statusMessage)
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
    <AuthShell title={PAGE_TITLE} subtitle="Choose a new password">
      <Stack gap={5}>
        <Show when={answer !== undefined}>
          <Alert tone="success" title={PAGE_TITLE}>{answer}</Alert>
          <TextLink id="lnkSignIn" to={SIGN_IN_PATHS.login}>Sign In</TextLink>
        </Show>
        <Show when={answer === undefined && token === ''}>
          <Alert tone="warning" title={PAGE_TITLE}>{SIGN_IN_MESSAGES.resetLinkIncomplete}</Alert>
          <TextLink id="lnkRequestNewLink" to={SIGN_IN_PATHS.forgotPassword}>Request A New Link</TextLink>
        </Show>
        <Show when={answer === undefined && token !== ''}>
          <Form id="formResetPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormTextField control={control} id="txtNewPassword" name="newPassword" size="lg" label="New Password" type="password" placeholder="Enter new password" autoComplete="new-password" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Lock} />} maxLength={SIGN_IN_FIELD_LIMITS.passwordMax} hint={NEW_PASSWORD_HINT} required />
            <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" size="lg" label="Confirm Password" type="password" placeholder="Enter new password again" autoComplete="new-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={SIGN_IN_FIELD_LIMITS.passwordMax} required />
            <FormActions variant="inline">
              <Button id="btnResetPassword" startIcon={<Icon as={Save} />} type="submit" variant="primary" loading={isSubmitting}>Reset Password</Button>
              <Button id="btnCancelResetPassword" startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(SIGN_IN_PATHS.login) }}>Cancel</Button>
            </FormActions>
          </Form>
          <Text tone="muted" size="sm">This is the same password you use on the parish site: changing it here changes it there too.</Text>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
