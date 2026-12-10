import { useState } from 'react'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate, toInputDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEndStaff } from '../../hooks/useStaff'
import type { StaffEndFormValues, StaffRow } from '../../types/Staff.types'
import { staffEndSchema } from '../../validators/Staff.validator'

export interface EndStaffModalProps {
  /** The row to end; null closes the dialog. */
  row: StaffRow | null
  pageTitle: string
  onClose: () => void
}

/** End a staff row: its last day (not in the future, not before Date From). The person's login goes when no other current row of the person is left (server rule). */
export function EndStaffModal({ row, pageTitle, onClose }: EndStaffModalProps) {
  //#region Hooks
  const end = useEndStaff()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const today = todayIsoDate()
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<StaffEndFormValues>({ resolver: zodResolver(staffEndSchema(toInputDate(row?.dateFrom), today)), values: { dateTo: today } })
  //#endregion

  //#region Handlers
  const close = () => { setFormError(undefined); reset(); onClose() }

  const onValid = async (values: StaffEndFormValues) => {
    if (!row) return
    setFormError(undefined)
    try {
      notify.result(pageTitle, await end.mutateAsync({ id: row.id, dateTo: values.dateTo }))
      close()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StaffEndFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgEndStaff" open={row !== null} onClose={close} title="End Staff Role">
      <Form id="formEndStaff" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Text id="txtEndStaffHint" tone="muted">{`${row?.name ?? ''} - ${row?.jobRoleName ?? ''}`}</Text>
        <FormTextField id="dtpStaffDateTo" control={control} name="dateTo" label="Date To" type="date" required autoFocus placeholder="Select date to" />
        <FormRequiredNote id="txtEndStaffRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button id="btnSaveEndStaff" type="submit" variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={isSubmitting}>Save</Button>
          <Button id="btnCancelEndStaff" variant="outline" startIcon={<Icon as={X} />} onClick={close} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
