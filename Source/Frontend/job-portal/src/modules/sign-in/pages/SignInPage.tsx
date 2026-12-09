import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate, useNavigation } from 'react-router-dom'
import { Lock, LogIn, Mail } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/formControls'
import { env } from '@app/config/env'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import { usePasswordSignIn } from '../hooks/useSignIn'
import type { SignInFormValues } from '../types/SignIn.types'
import { SIGN_IN_PATHS, emptySignIn, toSignInInput } from '../utils/signInUtils'
import { SIGN_IN_FIELD_LIMITS, signInSchema } from '../validators/SignIn.validator'

const PAGE_TITLE = 'Sign In'

/**
 * The sign-in page of the Job Portal app (JP0b): the e-mail and the password of the parish site (`Authentication/SignIn`), next to the CFR launch. After a
 * sign-in the app goes on exactly as after a launch (`LaunchPage`): the session and the menu of the portal role are kept, then Choose Your Account when the
 * person has several accounts, else the dashboard. Every refusal shows the API's message unchanged (one text for an unknown e-mail and a wrong password).
 * `RequireAuth` sends a visitor without a session here; when the session ended (a 401), the API's message is shown once as "Session Expired". The password
 * is kept only in the form while the page is open: never stored, logged or put in a URL.
 */
export default function SignInPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const login = useSession((state) => state.login)
  const logout = useSession((state) => state.logout)
  const signIn = usePasswordSignIn()
  //#endregion

  //#region States
  const [notice] = useState(takeSessionNotice)
  const [formError, setFormError] = useState<string>()
  const cfrLoginUrl = env.cfrLoginUrl
  //#endregion

  //#region Form
  const { control, handleSubmit, resetField, formState: { isSubmitting } } = useForm<SignInFormValues>({ resolver: zodResolver(signInSchema), defaultValues: emptySignIn() })
  //#endregion

  //#region Functions
  const busy = isSubmitting || navigation.state !== 'idle'
  //#endregion

  //#region Handlers
  const handleValid = async (values: SignInFormValues) => {
    setFormError(undefined)
    // A new sign-in replaces any session of this browser, and the CFR widget values with it: this session does not come from CFR.
    logout()
    try {
      const { data } = await signIn.mutateAsync(toSignInInput(values))
      login(data.session.token, data.session.user, [], data.session.menu)
      void navigate(data.requiresChoice ? SIGN_IN_PATHS.chooseAccount : SIGN_IN_PATHS.home, { replace: true })
    } catch (e) {
      resetField('password')
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SignInFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)

  const handleGoToCfr = () => {
    if (cfrLoginUrl) globalThis.location.replace(cfrLoginUrl)
  }
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Job Portal">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session Expired">{notice}</Alert>
        </Show>
        <Form id="formSignIn" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={SIGN_IN_FIELD_LIMITS.email} required />
          <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={SIGN_IN_FIELD_LIMITS.passwordMax} action={<TextLink id="lnkForgotPassword" to={SIGN_IN_PATHS.forgotPassword}>Forgot Password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
        <Text tone="muted" size="sm">No password? Open Job Portal from the CFR app hub, or ask your parish office for sign-in access.</Text>
        <Show when={cfrLoginUrl}>
          <Text tone="muted">Open Job Portal from the CFR app hub to sign in.</Text>
          <Button id="btnGoToCfr" variant="outline" startIcon={<Icon as={LogIn} />} size="lg" fullWidth onClick={handleGoToCfr}>Go To CFR</Button>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
