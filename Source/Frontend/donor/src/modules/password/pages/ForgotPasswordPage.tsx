import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Mail, Send, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/form'
import { FormTextField } from '@app/components/formControls'
import { AuthShell, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useForgotPassword } from '../hooks/usePassword'
import type { ForgotPasswordFormValues } from '../types/Password.types'
import { PASSWORD_PATHS, emptyForgotPassword } from '../utils/passwordUtils'
import { PASSWORD_FIELD_LIMITS, forgotPasswordSchema } from '../validators/Password.validator'

const PAGE_TITLE = 'Forgot Password'

/**
 * Forgot password (legacy login-page link): the user types the e-mail of the account and the API sends a one-time reset link. The answer is the
 * same neutral message whether or not the account exists, so the page cannot be used to find out who has an account.
 */
export default function ForgotPasswordPage() {
  //#region Hooks
  const navigate = useNavigate()
  const forgot = useForgotPassword()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ForgotPasswordFormValues>({ resolver: zodResolver(forgotPasswordSchema), defaultValues: emptyForgotPassword() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ForgotPasswordFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await forgot.mutateAsync({ email: values.email }))
      void navigate(PASSWORD_PATHS.login, { replace: true })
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
        <Form id="formForgotPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={PASSWORD_FIELD_LIMITS.email} required />
          <FormActions variant="inline">
            <Button id="btnSendResetLink" startIcon={<Icon as={Send} />} type="submit" variant="primary" loading={isSubmitting}>Send Reset Link</Button>
            <Button id="btnCancelForgotPassword" startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(PASSWORD_PATHS.login) }}>Cancel</Button>
          </FormActions>
        </Form>
        <Text tone="muted" size="sm">If the email belongs to an account, a link to choose a new password is sent to it. The link works once and expires after 24 hours.</Text>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
