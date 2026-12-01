import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUpdateSchoolDaysApproval } from '../../hooks/useSchoolReports'
import type { ReportOption, SchoolDaysApprovalFormValues, SchoolDaysRow } from '../../types/SchoolReport.types'
import { toSchoolDaysApprovalInput, toSchoolDaysApprovalValues } from '../../utils/schoolReportUtils'
import { SCHOOL_DAYS_FIELD_LIMITS, schoolDaysApprovalSchema } from '../../validators/SchoolReport.validator'

interface SchoolDaysApprovalFormProps {
  school: SchoolDaysRow
  statuses: ReportOption[]
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the status and the optional reason. A refused save stays in the form. */
function SchoolDaysApprovalForm({ school, statuses, pageTitle, onClose }: SchoolDaysApprovalFormProps) {
  //#region Hooks
  const update = useUpdateSchoolDaysApproval()
  const schema = useMemo(() => schoolDaysApprovalSchema(statuses.map((status) => status.value)), [statuses])
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<SchoolDaysApprovalFormValues>({
    resolver: zodResolver(schema),
    defaultValues: toSchoolDaysApprovalValues(school),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: SchoolDaysApprovalFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await update.mutateAsync(toSchoolDaysApprovalInput(school.id, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<SchoolDaysApprovalFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formSchoolDaysApproval" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSelect id="ddlApprovalStatus" control={control} name="statusId" label="Approval Status" placeholder="Select approval status" required clearable={false} options={statuses} />
      <FormTextField id="txtApprovalReason" control={control} name="reason" label="Reason" placeholder="Enter reason" maxLength={SCHOOL_DAYS_FIELD_LIMITS.reason} autoComplete="off" />
      <FormRequiredNote id="txtSchoolDaysRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveSchoolDaysApproval" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSchoolDaysApproval" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface SchoolDaysApprovalModalProps {
  /** The school whose approval is changed; null when the dialog is closed. */
  school: SchoolDaysRow | null
  statuses: ReportOption[]
  pageTitle: string
  onClose: () => void
}

/**
 * "Update Approval" of one school's current school year. The legacy API replaces the year's approval (no history kept) and cuts the
 * reason to 50 characters; it checks no status, so the status must be one of the legacy list.
 */
export function SchoolDaysApprovalModal({ school, statuses, pageTitle, onClose }: SchoolDaysApprovalModalProps) {
  //#region Render
  return (
    <Modal id="dlgSchoolDaysApproval" open={school !== null} onClose={onClose} title={school ? `Update Approval: ${school.name}` : 'Update Approval'}>
      {school ? <SchoolDaysApprovalForm key={school.id} school={school} statuses={statuses} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
