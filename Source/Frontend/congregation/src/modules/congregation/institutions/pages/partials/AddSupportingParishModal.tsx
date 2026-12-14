import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { useAddSupportingParish, useInstitutionOptions } from '../../hooks/useInstitutions'
import type { InstitutionParishFormValues } from '../../types/Institution.types'
import { toParishOptions } from '../../utils/institutionUtils'
import { INSTITUTION_FIELD_LIMITS, institutionParishSchema } from '../../validators/Institution.validator'

export interface AddSupportingParishModalProps {
  institutionId: number
  /** The institution's diocese: only its parishes are offered. */
  dioceseId: number | undefined
  pageTitle: string
  onClose: () => void
}

/** The Add Supporting Parish dialog (a short form): a parish of the institution's diocese, the date the support started and notes. It closes after a successful save. */
export function AddSupportingParishModal({ institutionId, dioceseId, pageTitle, onClose }: AddSupportingParishModalProps) {
  //#region Hooks
  const add = useAddSupportingParish(institutionId)
  const options = useInstitutionOptions()
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<InstitutionParishFormValues>({ resolver: zodResolver(institutionParishSchema), defaultValues: { parishId: '', startedOn: todayIsoDate(), notes: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: InstitutionParishFormValues) => {
    add.mutate({ parishId: toPositiveInt(values.parishId) ?? 0, startedOn: values.startedOn, notes: emptyToUndefined(values.notes) ?? null }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<InstitutionParishFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAddSupportingParish"
      open
      onClose={onClose}
      title="Add Supporting Parish"
      footer={(
        <>
          <Button id="btnSaveSupportingParish" variant="primary" startIcon={<Icon as={Save} />} loading={add.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelSupportingParish" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSelect id="ddlSupportingParish" control={control} name="parishId" label="Parish" required placeholder="Select parish" options={toParishOptions(options.data?.parishes ?? [], dioceseId)} loading={options.isFetching} />
        <FormTextField id="dtpSupportStartedOn" control={control} name="startedOn" label="Started On" type="date" required placeholder="Select started on" max={todayIsoDate()} />
        <FormTextarea id="txtaSupportNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={INSTITUTION_FIELD_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
