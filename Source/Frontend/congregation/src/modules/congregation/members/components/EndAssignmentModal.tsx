import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormRequiredNote, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEndAssignment } from '../hooks/useMembers'
import type { Assignment, AssignmentEndFormValues } from '../types/Member.types'
import { assignmentPlace } from '../utils/memberUtils'
import { assignmentEndSchema } from '../validators/Member.validator'

export interface EndAssignmentModalProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  assignment: Assignment
  onClose: () => void
}

/** The End Assignment dialog of a current assignment: the end date (not in the future, not before the start). The assignment stays in the list as ended. */
export function EndAssignmentModal({ pageTitle, assignment, onClose }: EndAssignmentModalProps) {
  //#region Hooks
  const end = useEndAssignment()
  //#endregion

  //#region Form
  const startDate = toInputDate(assignment.startDate)
  const { control, handleSubmit } = useForm<AssignmentEndFormValues>({ resolver: zodResolver(assignmentEndSchema(startDate)), defaultValues: { endDate: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: AssignmentEndFormValues) => {
    end.mutate({ id: assignment.id, endDate: values.endDate }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<AssignmentEndFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgEndAssignment"
      open
      onClose={onClose}
      title="End Assignment"
      footer={(
        <>
          <Button id="btnConfirmEndAssignment" variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={end.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelEndAssignment" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormRequiredNote id="txtRequiredNote" />
        <Text id="txtEndAssignmentPlace">{assignmentPlace(assignment)}</Text>
        <FormTextField id="dtpAssignmentEndDate" control={control} name="endDate" label="End Date" type="date" required autoFocus placeholder="Select end date" min={startDate} max={todayIsoDate()} />
      </Stack>
    </Modal>
  )
  //#endregion
}
