import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Building2, Check, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigation } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions } from '@app/components/form'
import { FormSelect } from '@app/components/formControls'
import { AuthShell, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSelectOrganization } from '../../hooks/useSignIn'
import type { DonorOrganization, SelectOrganizationFormValues, SignInOutcome } from '../../types/SignIn.types'
import { emptySelectOrganization, toOrganizationIds, toOrganizationOptions, toSelectOrganizationInput } from '../../utils/signInUtils'
import { selectOrganizationSchema } from '../../validators/SignIn.validator'

const PAGE_TITLE = 'Choose Organization'

interface OrganizationChooserProps {
  /** The token the sign-in issued; it goes only with the `SelectOrganization` call. */
  token: string
  /** The organisations where the user is Admin (the API's list). */
  organizations: DonorOrganization[]
  /** The answer of the choice: the session to keep. */
  onChosen: (outcome: SignInOutcome) => void
  /** Back to the sign-in form. */
  onCancel: () => void
}

/** The organisation chooser of an Admin who works in several organisations (legacy `Check-Admin-Access`): the session is scoped to the one chosen. */
export function OrganizationChooser({ token, organizations, onChosen, onCancel }: OrganizationChooserProps) {
  //#region Hooks
  const navigation = useNavigation()
  const select = useSelectOrganization()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => selectOrganizationSchema(toOrganizationIds(organizations)), [organizations])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SelectOrganizationFormValues>({ resolver: zodResolver(schema), defaultValues: emptySelectOrganization() })
  //#endregion

  //#region Functions
  const options = useMemo(() => toOrganizationOptions(organizations), [organizations])
  const busy = isSubmitting || navigation.state !== 'idle'
  //#endregion

  //#region Handlers
  const handleValid = async (values: SelectOrganizationFormValues) => {
    setFormError(undefined)
    try {
      onChosen((await select.mutateAsync(toSelectOrganizationInput(token, values))).data)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<SelectOrganizationFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="You manage more than one organization">
      <Stack gap={5}>
        <Form id="formChooseOrganization" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE}>
          <FormSelect control={control} id="ddlOrganization" name="organizationId" label="Organization" placeholder="Select organization" options={options} startIcon={<Icon as={Building2} />} clearable={false} required />
          <FormActions variant="inline">
            <Button id="btnContinue" startIcon={<Icon as={Check} />} type="submit" variant="primary" loading={busy}>Continue</Button>
            <Button id="btnCancelChooseOrganization" startIcon={<Icon as={X} />} variant="outline" onClick={onCancel}>Cancel</Button>
          </FormActions>
        </Form>
        <Text tone="muted" size="sm">You can work in one organization at a time. Sign in again to change it.</Text>
      </Stack>
    </AuthShell>
  )
  //#endregion
}
