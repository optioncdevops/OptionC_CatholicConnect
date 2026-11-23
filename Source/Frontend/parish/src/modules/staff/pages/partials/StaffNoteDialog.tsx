import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateStaffNote, useStaffNote, useUpdateStaffNote } from '../../hooks/useStaffNotes'
import type { StaffNote, StaffNoteFormValues } from '../../types/Staff.types'
import { emptyStaffNote, toStaffNoteFormValues, toStaffNoteInput, toStaffNoteUpdateInput } from '../../utils/staffUtils'
import { STAFF_NOTE_FIELD_LIMITS, staffNoteSchema } from '../../validators/Staff.validator'

interface StaffNoteFormProps {
  staffId: number
  /** The note to edit; undefined for an add. */
  note?: StaffNote
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the date, the optional title and the text. A refused save stays in the form. */
function StaffNoteForm({ staffId, note, pageTitle, onClose }: StaffNoteFormProps) {
  //#region Hooks
  const create = useCreateStaffNote()
  const update = useUpdateStaffNote()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => staffNoteSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StaffNoteFormValues>({
    resolver: zodResolver(schema),
    defaultValues: note ? toStaffNoteFormValues(note) : emptyStaffNote(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: StaffNoteFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, note ? await update.mutateAsync(toStaffNoteUpdateInput(note.id, staffId, values)) : await create.mutateAsync(toStaffNoteInput(staffId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StaffNoteFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const today = todayIsoDate()

  return (
    <Form id="formStaffNote" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="dtpNoteDate" name="noteDate" label="Date" type="date" required autoFocus placeholder="Select date" max={today} />
      <FormTextField control={control} id="txtNoteTitle" name="title" label="Title" placeholder="Enter title" maxLength={STAFF_NOTE_FIELD_LIMITS.title} />
      <FormTextarea control={control} id="txtaNote" name="notes" label="Note" required placeholder="Enter note" rows={4} maxLength={STAFF_NOTE_FIELD_LIMITS.notes} />
      <FormRequiredNote id="txtNoteRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveStaffNote" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelStaffNote" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface StaffNoteDialogProps {
  staffId: number
  open: boolean
  /** The id of the note to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add Note" / "Edit Note" of the Notes card (legacy dialog). An edit reads the note from the API first, so the dialog always shows what is stored. */
export function StaffNoteDialog({ staffId, open, editId, pageTitle, onClose }: StaffNoteDialogProps) {
  //#region Hooks
  const existing = useStaffNote(editId)
  const waiting = editId !== undefined && existing.isLoading
  //#endregion

  //#region Render
  return (
    <Modal id="dlgStaffNote" open={open} onClose={onClose} title={editId === undefined ? 'Add Note' : 'Edit Note'}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={editId !== undefined && existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <StaffNoteForm key={editId ?? 0} staffId={staffId} note={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
