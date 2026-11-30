import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { Lock, LogIn, Mail, UserCheck } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/formControls'
import { AuthShell, Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useForgotPassword, useSignIn, useSignInAccounts } from '../hooks/useSignIn'
import type { SignInValues } from '../types/SignIn.types'
import { SIGN_IN_FIELD_LIMITS, signInSchema } from '../validators/SignIn.validator'

const PAGE_TITLE = 'Seminary Portal'

/** The password the prototype accounts fill in (any password signs a known e-mail in). */
const PROTOTYPE_PASSWORD = 'prototype'

/**
 * Sign-in of the Seminary Portal: e-mail and password. A person linked to two or more seminaries chooses one next; everyone else enters the portal.
 * The prototype lists its accounts under the form so a reviewer can sign in as each role.
 */
export default function LoginPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const signIn = useSignIn()
  const forgot = useForgotPassword()
  const { data: accounts = [] } = useSignInAccounts()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue } = useForm<SignInValues>({ resolver: zodResolver(signInSchema), mode: 'onBlur', defaultValues: { email: '', password: '' } })
  const busy = signIn.isPending || navigation.state !== 'idle'
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    signIn.mutate(values, {
      onSuccess: (result) => {
        const from = (location.state as { from?: string } | null)?.from
        void navigate(result.data.needsChoice ? '/choose-seminary' : from ?? '/', { replace: true })
      },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) })

  const handleForgot = () => {
    forgot.mutate(undefined, {
      onSuccess: (result) => { notify.result('Forgot Password', result) },
      onError: (e) => { notify.failure('Forgot Password', e) },
    })
  }

  const handleUseAccount = (email: string) => {
    setValue('email', email, { shouldValidate: true })
    setValue('password', PROTOTYPE_PASSWORD, { shouldValidate: true })
  }
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to Catholic Connect">
      <Stack gap={5}>
        <Form id="formSignIn" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={PAGE_TITLE}>
          <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter email" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} maxLength={SIGN_IN_FIELD_LIMITS.email} startIcon={<Icon as={Mail} />} autoFocus required />
          <FormTextField
            control={control} id="txtPassword" name="password" size="lg" label="Password" type="password" placeholder="Enter password" autoComplete="current-password" maxLength={SIGN_IN_FIELD_LIMITS.password} startIcon={<Icon as={Lock} />} required
            action={<Button id="btnForgotPassword" variant="ghost" size="xs" loading={forgot.isPending} onClick={handleForgot}>Forgot Password?</Button>}
          />
          <Button id="btnSignIn" startIcon={<Icon as={LogIn} />} type="submit" loading={busy} size="lg" fullWidth>{busy ? 'Signing In…' : 'Sign In'}</Button>
        </Form>
        <SecondaryCard id="cardPrototypeAccounts" title="Prototype Accounts" description="Pick a person to fill in the form; any password works." actions={<Badge tone="gold">Prototype</Badge>}>
          <Stack gap={2}>
            {accounts.map((account) => (
              <Row key={account.key} justify="between" gap={3}>
                <Stack gap={0}>
                  <Text weight="semibold">{account.name}</Text>
                  <Text size="xs" tone="muted">{account.roleLabel} · {account.email}</Text>
                </Stack>
                <Button id={`btnUseAccount${account.key.replace('-', '')}`} variant="outline" size="xs" startIcon={<Icon as={UserCheck} />} onClick={() => { handleUseAccount(account.email) }}>Use</Button>
              </Row>
            ))}
          </Stack>
        </SecondaryCard>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
