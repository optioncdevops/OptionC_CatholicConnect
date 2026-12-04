import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSection, FormTextField } from '@app/components/form'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSendCode, useVerifyEmail } from '../hooks/useAccount'
import type { VerifyEmailFormValues } from '../types/Account.types'
import { toReturnState } from '../utils/accountUtils'
import { ACCOUNT_FIELD_LIMITS, verifyEmailSchema } from '../validators/Account.validator'

const PAGE_TITLE = 'Verify Email'

/** Verify the e-mail address with the six-digit code the API mails; the code never comes back to the browser. */
export default function VerifyEmailPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const user = useSession((s) => s.user)
  const sendCode = useSendCode()
  const verify = useVerifyEmail()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<VerifyEmailFormValues>({ resolver: zodResolver(verifyEmailSchema), defaultValues: { code: '' } })
  //#endregion

  //#region Handlers
  const requestCode = () => {
    sendCode.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const onValid = async (values: VerifyEmailFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await verify.mutateAsync(values))
      const back = toReturnState(location.state)
      void navigate(back.from ?? '/my-events', { state: back.fromState })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<VerifyEmailFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={user?.emailVerified}>
        <Alert tone="success" title={PAGE_TITLE}>This Email Address Is Already Verified.</Alert>
      </Show>
      <Show when={!user?.emailVerified}>
        <Form id="formVerifyEmail" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormRequiredNote id="txtVerifyEmailRequiredNote" />
          <FormSection id="sectionVerifyEmail" title="Email Verification" description={user ? `A code is sent to ${user.email}.` : undefined}>
            <FormTextField control={control} id="txtVerificationCode" name="code" label="Verification Code" inputMode="numeric" autoComplete="one-time-code" autoFocus required placeholder="Enter verification code" maxLength={ACCOUNT_FIELD_LIMITS.code} />
            <Text tone="subtle" size="xs">The code is valid for 15 minutes and can be tried 5 times; a new code replaces the old one.</Text>
          </FormSection>
          <FormActions>
            <Button id="btnVerifyEmailSave" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            <Button id="btnSendVerificationCode" variant="outline" loading={sendCode.isPending} onClick={requestCode}>Send Code</Button>
          </FormActions>
        </Form>
      </Show>
    </Stack>
  )
  //#endregion
}
