import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormRequiredNote, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { joinFilled } from '@app/utilities/valueConvert'
import { useRecordReturn } from '../hooks/useMembers'
import type { Absence, AbsenceReturnFormValues } from '../types/Member.types'
import { absenceReturnSchema } from '../validators/Member.validator'

export interface RecordReturnModalProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  absence: Absence
  onClose: () => void
}

/** The Record Return dialog of an absence that is not returned: the return date (not in the future, not before the start). */
export function RecordReturnModal({ pageTitle, absence, onClose }: RecordReturnModalProps) {
  //#region Hooks
  const record = useRecordReturn()
  //#endregion

  //#region Form
  const startDate = toInputDate(absence.startDate)
  const { control, handleSubmit } = useForm<AbsenceReturnFormValues>({ resolver: zodResolver(absenceReturnSchema(startDate)), defaultValues: { returnDate: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: AbsenceReturnFormValues) => {
    record.mutate({ id: absence.id, returnDate: values.returnDate }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<AbsenceReturnFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgRecordReturn"
      open
      onClose={onClose}
      title="Record Return"
      footer={(
        <>
          <Button id="btnConfirmRecordReturn" variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={record.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelRecordReturn" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormRequiredNote id="txtRequiredNote" />
        <Text id="txtRecordReturnAbsence">{joinFilled([absence.absencePurposeName, absence.city, absence.countryName])}</Text>
        <FormTextField id="dtpAbsenceReturnDateRecord" control={control} name="returnDate" label="Return Date" type="date" required autoFocus placeholder="Select return date" min={startDate} max={todayIsoDate()} />
      </Stack>
    </Modal>
  )
  //#endregion
}
