import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show, Stack } from '@app/components/layout'
import { InsetPanelAuthShell } from '@app/components/layout/InsetPanelAuthShell'
import { Form, FormTextField } from '@app/components/formControls'
import { Alert, Button, TextLink } from '@app/components/ui'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import { AUTHENTICATION_FIELD_LIMITS, signInSchema, type SignInFormValues } from '../validators/Authentication.validator'

export default function LoginPage() {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
  const [error, setError] = useState<string>()
  const [notice] = useState(takeSessionNotice)
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SignInFormValues>({ resolver: zodResolver(signInSchema), mode: 'onBlur', defaultValues: { email: '', password: '' } })

  const busy = isSubmitting || navigation.state !== 'idle'

  const submit = handleSubmit(async ({ email, password }) => {
    setError(undefined)
    try {
      const result = await authService.login(email, password)
      login(result.data.token, result.data.user, result.data.roles, result.data.menu)
      const from = (location.state as { from?: string } | null)?.from
      void navigate(from ?? '/', { replace: true })
    } catch (e) {
      setError(errorMessage(e))
    }
  })

  return (
    <InsetPanelAuthShell title="Welcome Back" subtitle="Sign in to your Parish Acutis administration portal.">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session Expired">{notice}</Alert>
        </Show>
        <Form id="formSignIn" onSubmit={(e) => { void submit(e) }} error={error} errorTitle="Welcome Back">
          <FormTextField control={control} id="txtEmail" name="email" size="lg" startIcon={null} label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" maxLength={AUTHENTICATION_FIELD_LIMITS.email} autoCapitalize="none" spellCheck={false} required />
          <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" maxLength={AUTHENTICATION_FIELD_LIMITS.passwordMax} autoCapitalize="none" spellCheck={false} startIcon={null} action={<TextLink id="lnkForgotPassword" to="/forgot-password">Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
      </Stack>
    </InsetPanelAuthShell>
  )
}
