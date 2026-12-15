import { zodResolver } from '@hookform/resolvers/zod'
import { Ban, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormRequiredNote, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useCloseInstitution } from '../../hooks/useInstitutions'
import type { InstitutionCloseFormValues, InstitutionDetail } from '../../types/Institution.types'
import { INSTITUTION_FIELD_LIMITS, institutionCloseSchema } from '../../validators/Institution.validator'

export interface CloseInstitutionModalProps {
  institution: InstitutionDetail
  pageTitle: string
  onClose: () => void
}

/**
 * The Close Institution dialog (decision IN21, prototype page 4a): the date it closed (not in the future, not before it was established) and a reason. The institution stays in the
 * register as closed and can be reopened; its sign-ins are switched off with the institution portal (phase IN2).
 */
export function CloseInstitutionModal({ institution, pageTitle, onClose }: CloseInstitutionModalProps) {
  //#region Hooks
  const close = useCloseInstitution()
  //#endregion

  //#region Form
  const establishedOn = toInputDate(institution.establishedOn)
  const { control, handleSubmit } = useForm<InstitutionCloseFormValues>({ resolver: zodResolver(institutionCloseSchema(establishedOn)), defaultValues: { closedOn: todayIsoDate(), closedReason: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: InstitutionCloseFormValues) => {
    close.mutate({ id: institution.id, closedOn: values.closedOn, closedReason: emptyToUndefined(values.closedReason) ?? null }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<InstitutionCloseFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgCloseInstitution"
      open
      onClose={onClose}
      title="Close Institution"
      footer={(
        <>
          <Button id="btnConfirmCloseInstitution" variant="danger" startIcon={<Icon as={Ban} />} loading={close.isPending} onClick={() => { void submit() }}>Close Institution</Button>
          <Button id="btnCancelCloseInstitution" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormRequiredNote id="txtRequiredNote" />
        <Text id="txtCloseInstitutionName">{institution.name} stays in the register as closed and can be reopened later.</Text>
        <FormTextField id="dtpInstitutionClosedOn" control={control} name="closedOn" label="Closed On" type="date" required autoFocus placeholder="Select closed on" min={establishedOn || undefined} max={todayIsoDate()} />
        <FormTextarea id="txtaInstitutionClosedReason" control={control} name="closedReason" label="Reason" placeholder="Enter reason" maxLength={INSTITUTION_FIELD_LIMITS.closedReason} />
      </Stack>
    </Modal>
  )
  //#endregion
}
