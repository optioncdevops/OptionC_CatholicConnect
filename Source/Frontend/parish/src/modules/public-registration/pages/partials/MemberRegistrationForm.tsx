import { useCallback, useMemo, useState } from 'react'
import { Send } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSection } from '@app/components/formControls'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRegisterMember } from '../../hooks/usePublicRegistration'
import type { PersonFormValues, RegistrationForm } from '../../types/PublicRegistration.types'
import { emptyPerson, toMemberRegistrationInput } from '../../utils/publicRegistrationUtils'
import { personSchema } from '../../validators/PublicRegistration.validator'
import { MemberAddressFields, MemberProfileFields } from './MemberDetailsFields'
import { PersonFields, type PersonFieldOptions } from './PersonFields'

export interface MemberRegistrationFormProps {
  registrationKey: string
  form: RegistrationForm
  options: PersonFieldOptions
  pageTitle: string
  /** Called after the parish has the registration. */
  onSent: (message: string) => void
}

/**
 * The member registration (legacy "Member Registration"): one person who wants to join the parish; the e-mail is required so the parish can answer. Like the
 * legacy form it also asks the member's own address and the study level, program, occupation and annual income (P62); the parish chooses a family at the
 * approval or lets the approval create a one-person family from this address (P61).
 */
export function MemberRegistrationForm({ registrationKey, form, options, pageTitle, onSent }: MemberRegistrationFormProps) {
  //#region Hooks
  const send = useRegisterMember()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const stateRequired = useCallback((countryId: string) => form.countries.find((country) => idToText(country.countryId) === countryId)?.hasStates ?? false, [form.countries])
  const schema = useMemo(() => personSchema(true, false, stateRequired), [stateRequired])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<PersonFormValues>({ resolver: zodResolver(schema), defaultValues: emptyPerson(form.parish) })
  //#endregion

  //#region Handlers
  const onValid = async (values: PersonFormValues) => {
    setFormError(undefined)
    try {
      const result = await send.mutateAsync(toMemberRegistrationInput(registrationKey, values))
      notify.result(pageTitle, result)
      onSent(result.statusMessage)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<PersonFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formMemberRegistration" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtMemberRequiredNote" placement="inline" />
      <FormSection id="sectionPersonalDetails" title="Personal Details">
        <PersonFields control={control} options={options} emailRequired cols={3} />
      </FormSection>
      <FormSection id="sectionMemberAddress" title="Address">
        <MemberAddressFields control={control} setValue={setValue} form={form} stateRequired={stateRequired} />
      </FormSection>
      <FormSection id="sectionMemberProfile" title="Education And Work">
        <MemberProfileFields control={control} setValue={setValue} options={options} />
      </FormSection>
      <FormActions>
        <Button startIcon={<Icon as={Send} />} id="btnSendMemberRegistration" type="submit" variant="primary" loading={isSubmitting}>Send Registration</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
