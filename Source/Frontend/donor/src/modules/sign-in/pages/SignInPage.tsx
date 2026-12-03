import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, LogIn, Mail, ShieldCheck } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form } from '@app/components/form'
import { FormTextField } from '@app/components/formControls'
import { AuthShell, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import { useSignIn } from '../hooks/useSignIn'
import type { DonorOrganization, SignInFormValues, SignInOutcome } from '../types/SignIn.types'
import { SIGN_IN_PATHS, emptySignIn, returnPathOf } from '../utils/signInUtils'
import { SIGN_IN_FIELD_LIMITS, signInSchema } from '../validators/SignIn.validator'
import { OrganizationChooser } from './partials/OrganizationChooser'

const PAGE_TITLE = 'Welcome back'

/** The organisation choice still to make after the sign-in: the token the sign-in issued and the organisations to choose from. */
interface PendingChoice {
  token: string
  organizations: DonorOrganization[]
}

/**
 * Sign-in of the Donor app (legacy login page and organisation chooser `Check-Admin-Access`). The API checks the password; an Admin of several
 * organisations then chooses one (`SelectOrganization`) before the session is kept. The page returns to the page the visitor asked for.
 */
export default function SignInPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const { login, logout } = useSession()
  const signIn = useSignIn()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [notice] = useState(takeSessionNotice)
  const [pending, setPending] = useState<PendingChoice | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SignInFormValues>({ resolver: zodResolver(signInSchema), mode: 'onBlur', defaultValues: emptySignIn() })
  //#endregion

  //#region Functions
  const busy = isSubmitting || navigation.state !== 'idle'

  /** Keeps the session and opens the page the visitor asked for, or asks for the organisation first. */
  const complete = (outcome: SignInOutcome) => {
    if (outcome.requiresOrganization) {
      setPending({ token: outcome.session.token, organizations: outcome.organizations })
      return
    }
    const { token, user, roles, menu } = outcome.session
    login(token, user, roles, menu)
    void navigate(returnPathOf(location.state, menu), { replace: true })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: SignInFormValues) => {
    setFormError(undefined)
    // A new sign-in replaces any session of this browser, so no earlier token goes with the calls of this one.
    logout()
    try {
      complete((await signIn.mutateAsync({ email: values.email, password: values.password })).data)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SignInFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)

  const handleCancelChoice = () => { setPending(null) }
  //#endregion

  //#region Render
  if (pending) return <OrganizationChooser token={pending.token} organizations={pending.organizations} onChosen={complete} onCancel={handleCancelChoice} />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to your EventGive account.">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session expired">{notice}</Alert>
        </Show>
        <Form compact id="formSignIn" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Mail} />} maxLength={SIGN_IN_FIELD_LIMITS.email} required />
          <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={SIGN_IN_FIELD_LIMITS.passwordMax} action={<TextLink id="lnkForgotPassword" to={SIGN_IN_PATHS.forgotPassword}>Forgot password?</TextLink>} required />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing in…' : 'Sign in'}</Button>
        </Form>
        <Row gap={2} align="start">
          <Icon as={ShieldCheck} size="md" />
          <Stack gap={0}>
            <Text tone="default" size="sm" weight="medium">Authorized access only</Text>
            <Text tone="muted" size="sm">Need access? Contact your administrator.</Text>
          </Stack>
        </Row>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
