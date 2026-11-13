import { useMemo, useState } from 'react'
import { Send } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRegisterMember } from '../../hooks/usePublicRegistration'
import type { PersonFormValues } from '../../types/PublicRegistration.types'
import { emptyPerson, toMemberRegistrationInput } from '../../utils/publicRegistrationUtils'
import { personSchema } from '../../validators/PublicRegistration.validator'
import { PersonFields, type PersonFieldOptions } from './PersonFields'

export interface MemberRegistrationFormProps {
  registrationKey: string
  options: PersonFieldOptions
  pageTitle: string
  /** Called after the parish has the registration. */
  onSent: () => void
}

/** The member registration (legacy "Member Registration"): one person who wants to join a family of the parish; the e-mail is required so the parish can answer. */
export function MemberRegistrationForm({ registrationKey, options, pageTitle, onSent }: MemberRegistrationFormProps) {
  //#region Hooks
  const send = useRegisterMember()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => personSchema(true, false), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<PersonFormValues>({ resolver: zodResolver(schema), defaultValues: emptyPerson() })
  //#endregion

  //#region Handlers
  const onValid = async (values: PersonFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await send.mutateAsync(toMemberRegistrationInput(registrationKey, values)))
      onSent()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<PersonFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors).join(' '))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formMemberRegistration" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtMemberRequiredNote" />
      <PersonFields control={control} options={options} emailRequired />
      <FormActions>
        <Button startIcon={<Icon as={Send} />} id="btnSendMemberRegistration" type="submit" variant="primary" loading={isSubmitting}>Send Registration</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
