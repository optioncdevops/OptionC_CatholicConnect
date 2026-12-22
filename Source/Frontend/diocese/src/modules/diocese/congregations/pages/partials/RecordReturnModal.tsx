import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { joinFilled } from '@app/utilities/valueConvert'
import { useRecordCongregationReturn } from '../../hooks/useCongregationDetails'
import type { CongregationAbsence, CongregationAbsenceReturnFormValues } from '../../types/Congregation.types'
import type { CongregationKindConfig } from '../../utils/congregationUtils'
import { congregationAbsenceReturnSchema } from '../../validators/Congregation.validator'

export interface RecordReturnModalProps {
  kind: CongregationKindConfig
  absence: CongregationAbsence
  onClose: () => void
}

/** The Record Return dialog of an absence: the return date (not in the future, not before the start). The absence stays in the list as returned. */
export function RecordReturnModal({ kind, absence, onClose }: RecordReturnModalProps) {
  //#region Hooks
  const record = useRecordCongregationReturn(kind)
  //#endregion

  //#region Form
  const startDate = toInputDate(absence.startDate)
  const { control, handleSubmit } = useForm<CongregationAbsenceReturnFormValues>({ mode: 'onChange', resolver: zodResolver(congregationAbsenceReturnSchema(startDate)), defaultValues: { returnDate: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationAbsenceReturnFormValues) => {
    record.mutate({ id: absence.id, returnDate: values.returnDate }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationAbsenceReturnFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgReturn${kind.label}Absence`}
      open
      onClose={onClose}
      title="Record Return"
      footer={(
        <>
          <Button id={`btnConfirmReturn${kind.label}Absence`} variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={record.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancelReturn${kind.label}Absence`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Text id="txtReturnAbsencePlace">{joinFilled([absence.city, absence.countryName])}</Text>
        <FormTextField id="dtpAbsenceReturn" control={control} name="returnDate" label="Return Date" type="date" explainYearRange required autoFocus placeholder="Select return date" min={startDate} />
      </Stack>
    </Modal>
  )
  //#endregion
}
