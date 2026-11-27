import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Mail } from 'lucide-react'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Link, useLocation, useNavigate, useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/form'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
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

  //#region Effects
  // A toast of the page the visitor came from (a refused ticket choice) must not follow them here.
  useEffect(() => { notify.dismissAll() }, [])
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
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={returnState.from !== undefined}>
        <Alert tone="info" title="One More Step">Sign in, or create a free account with just your name, email and a password, to finish. Your choice is kept.</Alert>
      </Show>
      <Form id="formSignIn" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtSignInRequiredNote" />
        <FormSection id="sectionSignIn" title="Sign In Details" description="Sign in to book tickets and see your events.">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtSignInEmail" name="email" label="Email" type="email" autoComplete="email" autoFocus required placeholder="Enter email" maxLength={ACCOUNT_FIELD_LIMITS.email} startIcon={<Icon as={Mail} />} />
            <FormTextField control={control} id="txtSignInPassword" name="password" label="Password" type="password" autoComplete="current-password" required placeholder="Enter password" maxLength={ACCOUNT_FIELD_LIMITS.passwordMax} />
          </FormGrid>
        </FormSection>
        <FormActions variant="inline">
          <Button id="btnSignInSubmit" type="submit" loading={isSubmitting || navigation.state !== 'idle'}>Sign In</Button>
        </FormActions>
      </Form>
      <Text tone="subtle" size="sm">
        New here? <Link id="lnkCreateAccount" to="/sign-up" state={location.state}>Create An Account</Link>
      </Text>
    </Stack>
  )
  //#endregion
}
