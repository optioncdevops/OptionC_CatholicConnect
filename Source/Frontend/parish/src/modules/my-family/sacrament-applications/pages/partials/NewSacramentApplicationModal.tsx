import { useEffect, useMemo, useState } from 'react'
import { Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCreateSacramentApplication } from '../../hooks/useSacramentApplications'
import type { SacramentApplicationFormValues, SacramentApplicationMember } from '../../types/SacramentApplication.types'
import { EMPTY_SACRAMENT_APPLICATION, toKindOptions, toMemberOptions, toSacramentApplicationInput } from '../../utils/sacramentApplicationUtils'
import { SACRAMENT_APPLICATION_LIMITS, sacramentApplicationSchema } from '../../validators/SacramentApplication.validator'

interface NewSacramentApplicationFormProps {
  members: SacramentApplicationMember[]
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the member, the sacrament the member may still be applied for, the preferred date and the notes. A refused save stays in the form with the API's message. */
function NewSacramentApplicationForm({ members, pageTitle, onClose }: NewSacramentApplicationFormProps) {
  //#region Hooks
  const create = useCreateSacramentApplication()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => sacramentApplicationSchema(), [])
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<SacramentApplicationFormValues>({ resolver: zodResolver(schema), defaultValues: EMPTY_SACRAMENT_APPLICATION })
  const memberId = useWatch({ control, name: 'memberId' })
  //#endregion

  //#region Functions
  const memberOptions = useMemo(() => toMemberOptions(members), [members])
  const kindOptions = useMemo(() => toKindOptions(members.find((member) => member.id === toPositiveInt(memberId))), [members, memberId])
  //#endregion

  //#region Effects
  useEffect(() => {
    setValue('kind', '')
  }, [memberId, setValue])
  //#endregion

  //#region Handlers
  const onValid = async (values: SacramentApplicationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await create.mutateAsync(toSacramentApplicationInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SacramentApplicationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formNewSacramentApplication" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={4}>
        <FormSelect control={control} id="ddlSacramentApplicationMember" name="memberId" label="Member" required placeholder="Select member" options={memberOptions} />
        <FormSelect control={control} id="ddlSacramentApplicationKind" name="kind" label="Sacrament" required placeholder="Select sacrament" options={kindOptions} disabled={kindOptions.length === 0} hint={memberId !== '' && kindOptions.length === 0 ? 'This member has received every sacrament or has an open application for it.' : undefined} />
        <FormTextField control={control} id="dtpSacramentApplicationPreferredDate" name="preferredDate" label="Preferred Date" type="date" placeholder="Select preferred date" />
        <FormTextarea control={control} id="txtaSacramentApplicationNotes" name="notes" label="Notes" placeholder="Enter notes for the parish office" rows={3} maxLength={SACRAMENT_APPLICATION_LIMITS.notes} />
        <FormRequiredNote id="txtNewSacramentApplicationRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Send} />} id="btnSubmitSacramentApplication" type="submit" variant="primary" loading={isSubmitting}>Apply</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelSacramentApplication" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Stack>
    </Form>
  )
  //#endregion
}

export interface NewSacramentApplicationModalProps {
  open: boolean
  members: SacramentApplicationMember[]
  pageTitle: string
  onClose: () => void
}

/** "New Sacrament Application": the Head of Family applies for Baptism, First Holy Communion or Confirmation of a member of the family. */
export function NewSacramentApplicationModal({ open, members, pageTitle, onClose }: NewSacramentApplicationModalProps) {
  //#region Render
  return (
    <Modal id="dlgNewSacramentApplication" open={open} onClose={onClose} title="New Sacrament Application" description="Choose the member and the sacrament; the parish office will review your application." size="md">
      {open && <NewSacramentApplicationForm members={members} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
  //#endregion
}
