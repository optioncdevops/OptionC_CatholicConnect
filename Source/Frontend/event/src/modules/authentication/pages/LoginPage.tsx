import { useState } from 'react'
import { Lock, LogIn, Mail, ShieldCheck } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { z } from 'zod'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { AuthShell, Row, Show, Stack, Text } from '@app/components/layout'
import { Form, FormTextField } from '@app/components/form'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import { accountService, isMemberPage, toSessionUser } from '@modules/participant-account'
import { useParticipantSession } from '@modules/participant-session'

// A preview of the server rules (the API validator is authoritative): the password strength rule applies when a password is set, not at
// sign-in, so an account with an older password can still sign in.
const schema = z.object({
  email: z.string().min(1, 'Email is required.').pipe(z.email('Enter a valid email address')),
  password: z.string().trim().min(1, 'Enter your password').max(40, 'At most 40 characters'),
})
type Values = z.infer<typeof schema>

export default function LoginPage() {
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
  const memberLogin = useParticipantSession((s) => s.login)
  const [error, setError] = useState<string>()
  const [notice] = useState(takeSessionNotice)
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<Values>({ resolver: zodResolver(schema), mode: 'onBlur', defaultValues: { email: '', password: '' } })

  const busy = isSubmitting || navigation.state !== 'idle'

  const invalid = (errors: FieldErrors<Values>) => { notify.error('Welcome back', collectFieldErrorMessages(errors)) }

  // One login page for everyone: staff sign in first and open the whole app; an e-mail that is not a staff user is tried as a member of the event portal, and a member opens only the event pages
  // (Find Events, the event, the checkout, My Events). The page a member returns to is the event page they came from, never a staff page.
  const submit = handleSubmit(async ({ email, password }) => {
    setError(undefined)
    const from = (location.state as { from?: string; fromState?: unknown } | null)?.from
    const fromState = (location.state as { fromState?: unknown } | null)?.fromState
    try {
      const result = await authService.login(email, password)
      login(result.data.token, result.data.user, result.data.roles, result.data.menu)
      // A member page (the checkout) is closed to staff, so an organizer who came from an event link lands on the Dashboard instead of looping back to the sign-in screen.
      void navigate(isMemberPage(from) ? '/' : (from ?? '/'), { replace: true })
    } catch (staffError) {
      try {
        const answer = await accountService.signIn({ email, password })
        memberLogin(answer.data.token, toSessionUser(answer.data.participant))
        void navigate(isMemberPage(from) ? from : '/find-events', { replace: true, state: isMemberPage(from) ? fromState : undefined })
      } catch {
        setError(errorMessage(staffError))
      }
    }
  }, invalid)

  return (
    <AuthShell title="Welcome back" subtitle="Sign in to your EventGive account.">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session expired">{notice}</Alert>
        </Show>
        <Form compact onSubmit={(e) => { void submit(e) }} error={error} errorTitle="Welcome back">
          <FormTextField control={control} id="txtEmail" name="email" label="Email" size="lg" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Mail} />} required />
          <FormTextField control={control} id="txtPassword" name="password" label="Password" size="lg" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} action={<TextLink id="lnkForgotPassword" to="/forgot-password">Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing in…' : 'Sign in'}</Button>
        </Form>
        <Row gap={2} align="start">
          <Icon as={ShieldCheck} size="md" />
          <Stack gap={0}>
            <Text tone="default" size="sm" weight="medium">Who can sign in</Text>
            <Text tone="muted" size="sm">Organizers: accounts are created by your administrator. Contact your administrator for access.</Text>
            <Text id="txtMemberLoginHint" tone="muted" size="sm">Event participants: sign in here, or <TextLink id="lnkCreateMemberAccount" to="/sign-up" state={location.state}>create an account</TextLink>.</Text>
          </Stack>
        </Row>
      </Stack>
    </AuthShell>
  )
}
