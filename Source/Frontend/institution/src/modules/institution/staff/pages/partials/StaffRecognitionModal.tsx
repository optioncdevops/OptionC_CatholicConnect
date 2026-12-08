import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, Skeleton } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveStaffRecognition, useStaffRecognition, useUpdateStaffRecognition } from '../../hooks/useStaffTracking'
import type { StaffMilestone, StaffRecognitionDetail, StaffRecognitionFormValues, StaffRecognitionTarget } from '../../types/StaffTracking.types'
import { MILESTONE_OPTIONS, toRecognitionFieldsInput, toRecognitionFormValues } from '../../utils/staffTrackingUtils'
import { STAFF_TRACKING_FIELD_LIMITS, staffRecognitionSchema } from '../../validators/StaffTracking.validator'

export interface StaffRecognitionModalProps {
  /** The award to edit, a new one (optionally a confirmed milestone); `undefined` closes the dialog. */
  target: StaffRecognitionTarget | undefined
  staffId: number
  pageTitle: string
  onClose: () => void
}

interface RecognitionFormProps {
  row: StaffRecognitionDetail | undefined
  milestone: StaffMilestone | undefined
  staffId: number
  pageTitle: string
  onClose: () => void
}

/** The fields of an award: title, awarded by, date, the milestone it confirms (5, 10 or 25 years, once per person) and a note. */
function RecognitionForm({ row, milestone, staffId, pageTitle, onClose }: RecognitionFormProps) {
  //#region Hooks
  const save = useSaveStaffRecognition()
  const update = useUpdateStaffRecognition()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const today = todayIsoDate()
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StaffRecognitionFormValues>({ resolver: zodResolver(staffRecognitionSchema(today)), defaultValues: toRecognitionFormValues(row, milestone, today) })
  //#endregion

  //#region Handlers
  const onValid = async (values: StaffRecognitionFormValues) => {
    const fields = toRecognitionFieldsInput(values)
    setFormError(undefined)
    try {
      if (row) notify.result(pageTitle, await update.mutateAsync({ ...fields, id: row.id }))
      else notify.result(pageTitle, await save.mutateAsync({ ...fields, staffId }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StaffRecognitionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formStaffRecognition" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormGrid cols={2}>
        <FormTextField id="txtRecognitionTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={STAFF_TRACKING_FIELD_LIMITS.title} />
        <FormTextField id="txtRecognitionAwardedBy" control={control} name="awardedBy" label="Awarded By" placeholder="Enter awarded by" maxLength={STAFF_TRACKING_FIELD_LIMITS.awardedBy} />
        <FormTextField id="dtpRecognitionAwardedOn" control={control} name="awardedOn" label="Awarded On" type="date" required placeholder="Select awarded on" />
        <FormSelect id="ddlRecognitionMilestone" control={control} name="milestoneYears" label="Milestone" placeholder="Select milestone" searchable={false} options={MILESTONE_OPTIONS} />
        <FormSpan>
          <FormTextarea id="txtaRecognitionNote" control={control} name="note" label="Note" placeholder="Enter note" rows={3} maxLength={STAFF_TRACKING_FIELD_LIMITS.note} />
        </FormSpan>
      </FormGrid>
      <FormRequiredNote id="txtRecognitionRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button id="btnSaveStaffRecognition" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
        <Button id="btnCancelStaffRecognition" variant="outline" startIcon={<Icon as={X} />} onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** Add or edit an award of the person (IN5-6); confirming a suggested milestone opens it with the milestone filled in. */
export function StaffRecognitionModal({ target, staffId, pageTitle, onClose }: StaffRecognitionModalProps) {
  //#region Hooks
  const existing = useStaffRecognition(target?.id)
  //#endregion

  //#region Render
  const isEdit = Boolean(target?.id)
  return (
    <Modal id="dlgStaffRecognition" open={target !== undefined} onClose={onClose} title={isEdit ? 'Edit Recognition' : 'Add Recognition'} size="lg">
      <Show when={isEdit && existing.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={target !== undefined && (!isEdit || existing.data)}>
        <RecognitionForm
          key={`${String(target?.id ?? 0)}-${String(target?.milestone?.milestoneYears ?? 0)}`}
          row={isEdit ? existing.data : undefined}
          milestone={target?.milestone}
          staffId={staffId}
          pageTitle={pageTitle}
          onClose={onClose}
        />
      </Show>
    </Modal>
  )
  //#endregion
}
