import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { Mail, Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useForgotPassword } from '../hooks/useSignIn'
import type { ForgotPasswordFormValues } from '../types/SignIn.types'
import { SIGN_IN_PATHS, emptyForgotPassword, toForgotPasswordInput } from '../utils/signInUtils'
import { SIGN_IN_FIELD_LIMITS, forgotPasswordSchema } from '../validators/SignIn.validator'

const PAGE_TITLE = 'Forgot Password'

/**
 * Forgot Password (JP0b): the person types the e-mail they sign in with and the API mails a one-time reset link to a person with a password. The answer is
 * the same neutral message for every e-mail and the page shows it unchanged, so the page cannot be used to find out who has an account.
 */
export default function ForgotPasswordPage() {
  //#region Hooks
  const navigate = useNavigate()
  const forgot = useForgotPassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [answer, setAnswer] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ForgotPasswordFormValues>({ resolver: zodResolver(forgotPasswordSchema), defaultValues: emptyForgotPassword() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ForgotPasswordFormValues) => {
    setFormError(undefined)
    try {
      const result = await forgot.mutateAsync(toForgotPasswordInput(values))
      notify.result(PAGE_TITLE, result)
      setAnswer(result.statusMessage)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ForgotPasswordFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="We will send a reset link to your email">
      <Stack gap={5}>
        <Show when={answer !== undefined}>
          <Alert tone="success" title={PAGE_TITLE}>{answer}</Alert>
          <TextLink id="lnkBackToSignIn" to={SIGN_IN_PATHS.login}>Back To Sign In</TextLink>
        </Show>
        <Show when={answer === undefined}>
          <Form id="formForgotPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={SIGN_IN_FIELD_LIMITS.email} required />
            <FormActions variant="inline">
              <Button id="btnSendResetLink" startIcon={<Icon as={Send} />} type="submit" variant="primary" loading={isSubmitting}>Send Reset Link</Button>
              <Button id="btnCancelForgotPassword" startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(SIGN_IN_PATHS.login) }}>Cancel</Button>
            </FormActions>
          </Form>
          <Text tone="muted" size="sm">The link works for people who sign in to the parish site with a password. It works once and expires after a day.</Text>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
