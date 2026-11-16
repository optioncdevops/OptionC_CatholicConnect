import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Mail } from 'lucide-react'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Link, useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/form'
import { Stack, Text } from '@app/components/layout'
import { Button, Card, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSignIn } from '../hooks/useAccount'
import type { SignInFormValues } from '../types/Account.types'
import { toReturnState } from '../utils/accountUtils'
import { ACCOUNT_FIELD_LIMITS, signInSchema } from '../validators/Account.validator'

const PAGE_TITLE = 'Sign In'

/** Participant sign-in. A signed-in participant returns to the page that sent them here (the checkout keeps its state), else to My Events. */
export default function SignInPage() {
  //#region Hooks
  const navigate = useNavigate()
  const navigation = useNavigation()
  const location = useLocation()
  const signIn = useSignIn()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SignInFormValues>({ resolver: zodResolver(signInSchema), defaultValues: { email: '', password: '' } })
  //#endregion

  //#region Functions
  const returnState = toReturnState(location.state)
  //#endregion

  //#region Handlers
  const onValid = async (values: SignInFormValues) => {
    setFormError(undefined)
    try {
      await signIn.mutateAsync(values)
      void navigate(returnState.from ?? '/my-events', { replace: true, state: returnState.fromState })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SignInFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors).join(' '))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6} align="center">
      <Card title={PAGE_TITLE} description="Sign in to book tickets and see your events.">
        <Stack gap={5}>
          <Form id="formSignIn" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
            <FormTextField control={control} id="txtSignInEmail" name="email" label="Email" type="email" autoComplete="email" autoFocus required placeholder="Enter email" maxLength={ACCOUNT_FIELD_LIMITS.email} startIcon={<Icon as={Mail} />} />
            <FormTextField control={control} id="txtSignInPassword" name="password" label="Password" type="password" autoComplete="current-password" required placeholder="Enter password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
            <Button id="btnSignInSubmit" type="submit" loading={isSubmitting || navigation.state !== 'idle'} fullWidth>Sign In</Button>
          </Form>
          <Text tone="subtle" size="sm">
            New here? <Link id="lnkCreateAccount" to="/sign-up" state={location.state}>Create An Account</Link>
          </Text>
        </Stack>
      </Card>
    </Stack>
  )
  //#endregion
}
