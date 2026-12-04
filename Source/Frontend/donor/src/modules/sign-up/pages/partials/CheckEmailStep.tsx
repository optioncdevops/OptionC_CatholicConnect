import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowRight, Building2, Mail, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/form'
import { FormSelect, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCheckEmail } from '../../hooks/useSignUp'
import type { CheckEmailFormValues, CheckedEmail, RegistrationOrganization } from '../../types/SignUp.types'
import { SIGN_UP_PATHS, emptyCheckEmail, toCheckEmailInput, toOrganizationOptions } from '../../utils/signUpUtils'
import { SIGN_UP_FIELD_LIMITS, checkEmailSchema } from '../../validators/SignUp.validator'

interface CheckEmailStepProps {
  /** The title of the page: the title of every toast and of the refused-check alert (rule F-11). */
  pageTitle: string
  /** The organisations open for sign-up. */
  organizations: RegistrationOrganization[]
  /** True while the organisations load. */
  loading: boolean
  /** The values of an earlier check, when the user came back from the second step. */
  previous: CheckedEmail | null
  /** A new e-mail or an existing account: go to the second step. */
  onChecked: (checked: CheckedEmail) => void
}

/** The first step of the sign-up (legacy `validate-publicuser-email`): the organisation and the e-mail, checked by the API. */
export function CheckEmailStep({ pageTitle, organizations, loading, previous, onChecked }: CheckEmailStepProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const check = useCheckEmail()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [memberMessage, setMemberMessage] = useState<string>()
  //#endregion

  //#region Form
  const organizationIds = useMemo(() => organizations.map((organization) => idToText(organization.organizationId)), [organizations])
  const schema = useMemo(() => checkEmailSchema(organizationIds), [organizationIds])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CheckEmailFormValues>({
    resolver: zodResolver(schema),
    defaultValues: previous ? { organizationId: idToText(previous.organizationId), email: previous.email } : emptyCheckEmail(),
  })
  //#endregion

  //#region Functions
  const options = useMemo(() => toOrganizationOptions(organizations), [organizations])
  //#endregion

  //#region Handlers
  const handleValid = async (values: CheckEmailFormValues) => {
    setFormError(undefined)
    setMemberMessage(undefined)
    const input = toCheckEmailInput(values)
    try {
      const result = await check.mutateAsync(input)
      // Already a member: the API's message says so and the sign-up stops here.
      if (result.data.status === 'AlreadyMember') setMemberMessage(result.statusMessage)
      else onChecked({ ...input, status: result.data.status, statusMessage: result.statusMessage })
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CheckEmailFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Form id="formCheckEmail" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={memberMessage}>
        <Alert tone="info" title={pageTitle}>{memberMessage}</Alert>
      </Show>
      <FormSelect control={control} id="ddlOrganization" name="organizationId" label="Organization" placeholder="Select organization" options={options} loading={loading} startIcon={<Icon as={Building2} />} clearable={false} required />
      <FormTextField control={control} id="txtEmail" name="email" size="lg" label="Email" type="email" placeholder="Enter your email address" autoComplete="email" inputMode="email" autoCapitalize="none" spellCheck={false} startIcon={<Icon as={Mail} />} maxLength={SIGN_UP_FIELD_LIMITS.email} required />
      <FormActions variant="inline">
        <Button id="btnCheckEmail" startIcon={<Icon as={ArrowRight} />} type="submit" variant="primary" loading={isSubmitting}>Continue</Button>
        <Button id="btnCancelSignUp" startIcon={<Icon as={X} />} variant="outline" onClick={() => { void navigate(SIGN_UP_PATHS.login, { state: routeState }) }}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
