import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Mail, Send, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextField } from '@app/components/formControls'
import { AuthShell, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useForgotPassword } from '../hooks/useAuthentication'
import type { ForgotPasswordFormValues } from '../types/Authentication.types'
import { AUTHENTICATION_PATHS, emptyForgotPassword } from '../utils/authenticationUtils'
import { AUTHENTICATION_FIELD_LIMITS, forgotPasswordSchema } from '../validators/Authentication.validator'

const PAGE_TITLE = 'Forgot Password'

/**
 * Forgot Password: the user types the e-mail of the account and the API mails a one-time link to set a new password (`Authentication/ForgotPassword`, the
 * same Set Password page as the invitation). The answer is the same neutral message whether or not the account exists.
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
      void navigate(AUTHENTICATION_PATHS.login, { replace: true })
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
    <AuthShell title={PAGE_TITLE} subtitle="We will send a link to set a new password to your email">
      <Stack gap={5}>
        <Form id="formForgotPassword" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={AUTHENTICATION_FIELD_LIMITS.email} required />
          <FormActions variant="inline">
            <Button id="btnSendLink" startIcon={<Icon as={Send} />} type="submit" variant="primary" loading={isSubmitting}>Send Link</Button>
            <Button id="btnCancelForgotPassword" startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(AUTHENTICATION_PATHS.login) }}>Cancel</Button>
          </FormActions>
        </Form>
        <Text tone="muted" size="sm">If the email belongs to an account, a link to set a new password is sent to it. The link works once and expires after 30 minutes.</Text>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
