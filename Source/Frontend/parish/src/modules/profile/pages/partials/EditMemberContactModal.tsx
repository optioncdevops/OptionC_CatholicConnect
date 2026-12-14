import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateMemberContact } from '../../hooks/useProfile'
import type { MemberContactFormValues, MemberProfile } from '../../types/Profile.types'
import { toMemberContactFormValues, toMemberContactInput } from '../../utils/profileUtils'
import { MEMBER_CONTACT_LIMITS, memberContactSchema } from '../../validators/Profile.validator'

interface EditMemberContactFormProps {
  member: MemberProfile
  pageTitle: string
  onClose: () => void
}

/** The member's Edit Contact form: the mobile number and the e-mail. A refused save stays in the form. */
function EditMemberContactForm({ member, pageTitle, onClose }: EditMemberContactFormProps) {
  //#region Hooks
  const update = useUpdateMemberContact()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MemberContactFormValues>({ resolver: zodResolver(memberContactSchema), defaultValues: toMemberContactFormValues(member) })
  //#endregion

  //#region Handlers
  const handleValid = async (values: MemberContactFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toMemberContactInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MemberContactFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formEditMemberContact" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtEditMemberContactRequiredNote" placement="inline" />
      <FormGrid cols={2}>
        <FormTextField control={control} id="txtEditMemberMobile" name="mobile" label="Mobile Number" type="tel" required autoFocus inputFormat="phone" placeholder="Enter mobile number" />
        <FormTextField control={control} id="txtEditMemberEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={MEMBER_CONTACT_LIMITS.email} autoComplete="off" hint="Your sign-in email does not change." />
      </FormGrid>
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveMemberContact" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMemberContact" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface EditMemberContactModalProps {
  member: MemberProfile
  open: boolean
  pageTitle: string
  onClose: () => void
}

/** "Edit Contact" of the member view (script 860): the member's own mobile number and e-mail, offered only when General Settings allows it. */
export function EditMemberContactModal({ member, open, pageTitle, onClose }: EditMemberContactModalProps) {
  //#region Render
  return (
    <Modal id="dlgEditMemberContact" open={open} onClose={onClose} title="Edit Contact" size="md">
      {open && <EditMemberContactForm key={member.id} member={member} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
