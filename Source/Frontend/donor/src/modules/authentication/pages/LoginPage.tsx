import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, LogIn, Mail, ShieldCheck } from '@app/components/icons/fontAwesome'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { z } from 'zod'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Row, Show, Stack, Text } from '@app/components/layout'
import { Form } from '@app/components/form'
import { FormTextField } from '@app/components/formControls'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { takeSessionNotice } from '@app/utilities/sessionNotice'

// A preview of the server rules (the API validator is authoritative): the password strength rule applies when a password is set, not at
// sign-in, so an account with an older password can still sign in.
const schema = z.object({
  email: z.email('Enter a valid email address'),
  password: z.string().min(1, 'Enter your password').max(40, 'At most 40 characters'),
})
type Values = z.infer<typeof schema>

export default function LoginPage() {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
  const [error, setError] = useState<string>()
  const [notice] = useState(takeSessionNotice)
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<Values>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: { email: '', password: '' } })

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
    <AuthShell title="Welcome Back" subtitle="Sign in to your EventGive account.">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session Expired">{notice}</Alert>
        </Show>
        <Form onSubmit={(e) => { void submit(e) }} error={error} errorTitle="Welcome Back">
          <FormTextField control={control} id="txtEmail" name="email" label="Email" size="lg" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none"  spellCheck={false} startIcon={<Icon as={Mail} />} required />
          <FormTextField control={control} id="txtPassword" name="password" label="Password" size="lg" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} action={<TextLink id="lnkForgotPassword" to="/forgot-password">Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
        <Row gap={2}><Icon as={ShieldCheck} /><Text tone="muted" size="sm">Access is limited to authorized personnel.</Text></Row>
      </Stack>
    </AuthShell>
  )
}
