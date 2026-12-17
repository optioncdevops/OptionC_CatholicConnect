import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, LogIn, Mail } from '@app/components/icons/fontAwesome'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { z } from 'zod'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { AuthShell, Stack, Text } from '@app/components/layout'
import { Form, FormTextField } from '@app/components/formControls'
import { Button, Icon, TextLink } from '@app/components/ui'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { takeSessionNotice } from '@app/utilities/sessionNotice'

const PAGE_TITLE = 'Welcome Back'

// A preview of the server rules (the API validator is authoritative): the password strength rule applies when a password is set, not at
// sign-in, so an account with an older password can still sign in.
const schema = z.object({
  email: z.string().trim().min(1, 'Email Is Required.').max(255, 'At most 255 characters').pipe(z.email('Enter a valid email address')),
  password: z.string().min(1, 'Enter your password').max(40, 'At most 40 characters'),
})
type Values = z.infer<typeof schema>

export default function LoginPage() {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
  useEffect(() => { const notice = takeSessionNotice(); if (notice) notify.warning('Session Expired', notice) }, [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<Values>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: { email: '', password: '' } })

  const busy = isSubmitting || navigation.state !== 'idle'

  const submit = handleSubmit(async ({ email, password }) => {
    try {
      const result = await authService.login(email, password)
      login(result.data.token, result.data.user, result.data.roles, result.data.menu)
      const from = (location.state as { from?: string } | null)?.from
      void navigate(from ?? '/', { replace: true })
    } catch (e) {
      notify.error(PAGE_TITLE, errorMessage(e))
    }
  })

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to the Parish portal of Catholic Manager">
      <Stack gap={5}>
        <Form onSubmit={(e) => { void submit(e) }}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Mail} />} required />
          <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} action={<TextLink id="lnkForgotPassword" to="/forgot-password">Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
        <Text tone="muted" size="sm">Secure access for authorized Catholic Manager users.</Text>
      </Stack>
    </AuthShell>
  )
}
