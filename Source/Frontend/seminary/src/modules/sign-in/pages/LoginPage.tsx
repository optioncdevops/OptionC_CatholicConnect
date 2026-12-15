import { useEffect } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { Lock, LogIn, Mail } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/formControls'
import { AuthShell } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { takeSessionNotice } from '@app/utilities/sessionNotice'
import { useSignIn } from '../hooks/useSignIn'
import type { SignInValues } from '../types/SignIn.types'
import { SIGN_IN_FIELD_LIMITS, signInSchema } from '../validators/SignIn.validator'

const PAGE_TITLE = 'Welcome Back'

/**
 * Sign-in of the Seminary Portal (Seminary API `Authentication/SignIn`): e-mail and password of an account the seminary's Admin created. A person linked to
 * two or more seminaries chooses one next; everyone else enters the portal.
 */
export default function LoginPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const signIn = useSignIn()
  //#endregion

  //#region Effects
  useEffect(() => { const notice = takeSessionNotice(); if (notice) notify.warning('Session Expired', notice) }, [])
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<SignInValues>({ resolver: zodResolver(signInSchema), mode: 'onBlur', defaultValues: { email: '', password: '' } })
  const busy = signIn.isPending || navigation.state !== 'idle'
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    signIn.mutate(values, {
      onSuccess: (result) => {
        const from = (location.state as { from?: string } | null)?.from
        void navigate(result.data.needsChoice ? '/choose-seminary' : from ?? '/', { replace: true })
      },
      onError: (e) => { notify.error(PAGE_TITLE, errorMessage(e)) },
    })
  }, (errors) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to the Seminary portal of Catholic Manager">
      <Form id="formSignIn" onSubmit={(e) => { void submit(e) }}>
        <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter email" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} maxLength={SIGN_IN_FIELD_LIMITS.email} startIcon={<Icon as={Mail} />} autoFocus required />
        <FormTextField control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter password" autoComplete="current-password" maxLength={SIGN_IN_FIELD_LIMITS.password} startIcon={<Icon as={Lock} />} required />
        <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
      </Form>
    </AuthShell>
  )
  //#endregion
}
