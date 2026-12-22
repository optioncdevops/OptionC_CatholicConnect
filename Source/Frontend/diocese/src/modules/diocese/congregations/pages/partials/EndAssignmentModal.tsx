import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEndCongregationAssignment } from '../../hooks/useCongregationDetails'
import type { CongregationAssignment, CongregationAssignmentEndFormValues } from '../../types/Congregation.types'
import { assignmentPlace, type CongregationKindConfig } from '../../utils/congregationUtils'
import { congregationAssignmentEndSchema } from '../../validators/Congregation.validator'

export interface EndAssignmentModalProps {
  kind: CongregationKindConfig
  assignment: CongregationAssignment
  onClose: () => void
}

/** The End Assignment dialog of a current assignment: the end date (not in the future, not before the start). The assignment stays in the list as ended. */
export function EndAssignmentModal({ kind, assignment, onClose }: EndAssignmentModalProps) {
  //#region Hooks
  const end = useEndCongregationAssignment(kind)
  //#endregion

  //#region Form
  const startDate = toInputDate(assignment.startDate)
  const { control, handleSubmit } = useForm<CongregationAssignmentEndFormValues>({ mode: 'onChange', resolver: zodResolver(congregationAssignmentEndSchema(startDate)), defaultValues: { endDate: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationAssignmentEndFormValues) => {
    end.mutate({ id: assignment.id, endDate: values.endDate }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationAssignmentEndFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgEnd${kind.label}Assignment`}
      open
      onClose={onClose}
      title="End Assignment"
      footer={(
        <>
          <Button id={`btnConfirmEnd${kind.label}Assignment`} variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={end.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancelEnd${kind.label}Assignment`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Text id="txtEndAssignmentPlace">{assignmentPlace(assignment)}</Text>
        <FormTextField id="dtpAssignmentEndDate" control={control} name="endDate" label="End Date" type="date" explainYearRange required autoFocus placeholder="Select end date" min={startDate} />
      </Stack>
    </Modal>
  )
  //#endregion
}
