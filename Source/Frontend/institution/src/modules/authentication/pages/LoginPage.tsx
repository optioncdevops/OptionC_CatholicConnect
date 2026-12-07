import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, LogIn, Mail } from '@app/components/icons/fontAwesome'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Form, FormTextField } from '@app/components/formControls'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import { useSignIn } from '../hooks/useAuthentication'
import type { ChooseInstitutionState, SignInFormValues } from '../types/Authentication.types'
import { AUTHENTICATION_PATHS, emptySignIn, returnPathFromState } from '../utils/authenticationUtils'
import { AUTHENTICATION_FIELD_LIMITS, signInSchema } from '../validators/Authentication.validator'

const PAGE_TITLE = 'Welcome Back'

/**
 * Sign In of the Institution portal: an Institution Admin or a staff member signs in with e-mail and password (Institution API, `Authentication/SignIn`). An
 * account of one institution goes straight in (the shared session store keeps the token, the user, the role and the menu of `Institution.ModuleFeature`); an
 * account of several institutions opens Choose Your Institution with the choice token (IN19).
 */
export default function LoginPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
  const logout = useSession((s) => s.logout)
  const signIn = useSignIn()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [notice] = useState(takeSessionNotice)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SignInFormValues>({ resolver: zodResolver(signInSchema), mode: 'onBlur', defaultValues: emptySignIn() })
  //#endregion

  //#region Functions
  const busy = isSubmitting || navigation.state !== 'idle'
  //#endregion

  //#region Handlers
  const submit = handleSubmit(async (values) => {
    setError(undefined)
    try {
      const { data } = await signIn.mutateAsync(values)
      const from = returnPathFromState(location.state)
      if (data.session) {
        login(data.session.token, data.session.user, data.session.roles, data.session.menu)
        void navigate(from, { replace: true })
      } else if (data.choice) {
        // A stored session of an earlier sign-in would replace the choice token on the next call: it is cleared first.
        logout()
        const state: ChooseInstitutionState = { choice: data.choice, from }
        void navigate(AUTHENTICATION_PATHS.chooseInstitution, { replace: true, state })
      }
    } catch (e) {
      setError(errorMessage(e))
    }
  })
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to the Institution portal of Catholic Manager">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session Expired">{notice}</Alert>
        </Show>
        <Form id="formSignIn" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={AUTHENTICATION_FIELD_LIMITS.email} required />
          <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={AUTHENTICATION_FIELD_LIMITS.passwordMax} action={<TextLink id="lnkForgotPassword" to={AUTHENTICATION_PATHS.forgot}>Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
        <Text tone="muted" size="sm">Secure access for the administrators and staff of an institution.</Text>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
