import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { OfficeTimingFormRow } from '../../types/WorshipPlanner.types'
import { emptyOfficeTimingRow } from '../../utils/worshipPlannerUtils'
import { OFFICE_DAY_OPTIONS, officeTimingRowSchema } from '../../validators/WorshipPlanner.validator'

export interface OfficeTimingDialogProps {
  open: boolean
  /** The row to edit; undefined for an add. */
  row?: OfficeTimingFormRow
  pageTitle: string
  onSave: (row: OfficeTimingFormRow) => void
  onClose: () => void
}

/** "Add Office Timing" / "Edit Office Timing": a week day with the opening and the closing time, kept in the settings form and saved with it (script 862). */
export function OfficeTimingDialog({ open, row, pageTitle, onSave, onClose }: OfficeTimingDialogProps) {
  //#region Form
  const { control, handleSubmit } = useForm<OfficeTimingFormRow>({ resolver: zodResolver(officeTimingRowSchema), defaultValues: row ?? emptyOfficeTimingRow() })
  //#endregion

  //#region Handlers
  const onValid = (values: OfficeTimingFormRow) => {
    onSave({ ...values, dayName: OFFICE_DAY_OPTIONS.find((option) => option.value === values.dayId)?.label ?? values.dayName })
  }

  const onInvalid = (errors: FieldErrors<OfficeTimingFormRow>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgOfficeTiming" open={open} onClose={onClose} title={row ? 'Edit Office Timing' : 'Add Office Timing'}>
      <Form id="formOfficeTiming" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormSelect control={control} id="ddlOfficeDay" name="dayId" label="Day" required placeholder="Select day" options={OFFICE_DAY_OPTIONS} />
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtOfficeOpensAt" name="opensAt" label="Opening Time" type="time" required placeholder="Enter opening time" />
          <FormTextField control={control} id="txtOfficeClosesAt" name="closesAt" label="Closing Time" type="time" required placeholder="Enter closing time" />
        </FormGrid>
        <FormRequiredNote id="txtOfficeTimingRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveOfficeTiming" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelOfficeTiming" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
