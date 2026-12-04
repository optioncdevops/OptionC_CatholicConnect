import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Lock, UserPlus, UserRound, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid } from '@app/components/form'
import { FormPhoneField, FormTextField } from '@app/components/formControls'
import { Fact, Show } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { PASSWORD_HINT } from '@app/utilities/passwordRule'
import { useSignUp } from '../../hooks/useSignUp'
import type { CheckedEmail, SignUpFormValues } from '../../types/SignUp.types'
import { SIGN_UP_PATHS, emptySignUp, toSignUpInput } from '../../utils/signUpUtils'
import { SIGN_UP_FIELD_LIMITS, signUpSchema } from '../../validators/SignUp.validator'

interface SignUpDetailsStepProps {
  /** The title of the page: the title of every toast and of the refused-save alert (rule F-11). */
  pageTitle: string
  /** The checked organisation and e-mail, with the API's answer. */
  checked: CheckedEmail
  /** The name of the checked organisation. */
  organizationName: string
  /** Cancel: back to the first step. */
  onBack: () => void
}

/**
 * The second step of the sign-up (legacy `donor-registration` and `ValidateUserViaEmail`): a new e-mail gives the name, the phone number and a password twice; an
 * existing account gives only its password and is added to the organisation. The account is a Donor; the API decides the role.
 */
export function SignUpDetailsStep({ pageTitle, checked, organizationName, onBack }: SignUpDetailsStepProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const signUp = useSignUp()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isNew = checked.status === 'New'
  const schema = useMemo(() => signUpSchema(checked.status), [checked.status])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SignUpFormValues>({ resolver: zodResolver(schema), defaultValues: emptySignUp() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: SignUpFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await signUp.mutateAsync(toSignUpInput(checked, values)))
      void navigate(SIGN_UP_PATHS.login, { replace: true, state: routeState })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SignUpFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Form id="formSignUp" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={!isNew}>
        <Alert tone="info" title={pageTitle}>{checked.statusMessage}</Alert>
      </Show>
      <FormGrid cols={1}>
        <Fact id="txtSignUpOrganization" label="Organization" value={organizationName} />
        <Fact id="txtSignUpEmail" label="Email" value={checked.email} />
      </FormGrid>
      <Show when={isNew}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" placeholder="Enter first name" autoComplete="given-name" autoFocus startIcon={<Icon as={UserRound} />} maxLength={SIGN_UP_FIELD_LIMITS.firstName} required />
          <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" placeholder="Enter last name" autoComplete="family-name" startIcon={<Icon as={UserRound} />} maxLength={SIGN_UP_FIELD_LIMITS.lastName} required />
        </FormGrid>
        <FormPhoneField control={control} id="txtPhoneNumber" name="phoneNumber" label="Phone Number" placeholder="(###) ###-####" autoComplete="tel" required />
        <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" placeholder="Enter password" autoComplete="new-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={SIGN_UP_FIELD_LIMITS.passwordMax} hint={PASSWORD_HINT} required />
        <FormTextField control={control} id="txtConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" placeholder="Re-enter password" autoComplete="new-password" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Lock} />} maxLength={SIGN_UP_FIELD_LIMITS.passwordMax} required />
      </Show>
      <Show when={!isNew}>
        <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" placeholder="Enter your password" autoComplete="current-password" autoCapitalize="none" spellCheck={false} autoFocus startIcon={<Icon as={Lock} />} maxLength={SIGN_UP_FIELD_LIMITS.passwordMax} required />
      </Show>
      <FormActions variant="inline">
        <Button id="btnSignUp" startIcon={<Icon as={UserPlus} />} type="submit" variant="primary" loading={isSubmitting}>Sign Up</Button>
        <Button id="btnCancelSignUpDetails" startIcon={<Icon as={X} />} variant="outline" onClick={onBack}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
