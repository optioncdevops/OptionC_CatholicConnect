import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, LogIn, Mail } from '@app/components/icons/fontAwesome'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Form, FormTextField } from '@app/components/formControls'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { authService } from '@app/services/authService'
import { useSession } from '@app/stores/sessionStore'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import type { SignInFormValues } from '../types/Authentication.types'
import { AUTHENTICATION_PATHS, emptySignIn, returnPathFromState } from '../utils/authenticationUtils'
import { AUTHENTICATION_FIELD_LIMITS, signInSchema } from '../validators/Authentication.validator'

const PAGE_TITLE = 'Welcome Back'

/**
 * Sign In of the Congregation portal: a Provincial or a Local Superior signs in with e-mail and password (Congregation API, `Authentication/SignIn`, the
 * `Congregation` JWT scheme). The token, the user, the role and the menu the API sent (`Congregation.ModuleFeature`) are kept by the shared session store.
 */
export default function LoginPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const login = useSession((s) => s.login)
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
  const submit = handleSubmit(async ({ email, password }) => {
    setError(undefined)
    try {
      const result = await authService.login(email, password)
      login(result.data.token, result.data.user, result.data.roles, result.data.menu)
      void navigate(returnPathFromState(location.state), { replace: true })
    } catch (e) {
      setError(errorMessage(e))
    }
  })
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to the Congregation portal of Catholic Manager">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session Expired">{notice}</Alert>
        </Show>
        <Form id="formSignIn" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={AUTHENTICATION_FIELD_LIMITS.email} required />
          <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={AUTHENTICATION_FIELD_LIMITS.passwordMax} action={<TextLink id="lnkForgotPassword" to={AUTHENTICATION_PATHS.forgot}>Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
        <Text tone="muted" size="sm">Secure access for the provincials and local superiors of a congregation.</Text>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
