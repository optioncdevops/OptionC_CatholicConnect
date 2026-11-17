import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Mail } from 'lucide-react'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { z } from 'zod'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Form, FormTextField } from '@app/components/form'
import { Alert, Button, Icon } from '@app/components/ui'
import { env } from '@app/config/env'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'

// A preview of the server rules (the API validator is authoritative): the password strength rule applies when a password is set, not at
// sign-in, so an account with an older password can still sign in.
const schema = z.object({
  email: z.string().min(1, 'Email Is Required.').pipe(z.email('Enter a valid email address')),
  password: z.string().min(1, 'Enter your password').max(40, 'At most 40 characters'),
})
type Values = z.infer<typeof schema>

export default function LoginPage() {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
  const [error, setError] = useState<string>()
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<Values>({ resolver: zodResolver(schema), defaultValues: { email: '', password: '' } })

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
    <AuthShell title="Welcome Back" subtitle="Sign in to continue">
      <Stack gap={5}>
        <Show when={env.useMockApi}>
          <Alert tone="info" title="Prototype Mode">Use any email and a password of 8 or more characters.</Alert>
        </Show>
        <Form onSubmit={(e) => { void submit(e) }} error={error} errorTitle="Welcome Back">
          <FormTextField control={control} name="email" label="Email" type="email" autoComplete="email" startIcon={<Icon as={Mail} />} required />
          <FormTextField control={control} name="password" label="Password" type="password" autoComplete="current-password" required />
          <Button type="submit" loading={isSubmitting || navigation.state !== 'idle'} fullWidth>Sign In</Button>
        </Form>
        <Text tone="subtle" size="xs">Access is limited to authorised staff.</Text>
      </Stack>
    </AuthShell>
  )
}
