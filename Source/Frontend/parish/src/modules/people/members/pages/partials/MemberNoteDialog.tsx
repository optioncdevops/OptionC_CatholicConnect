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
import { useCreateMemberNote, useMemberNote, useUpdateMemberNote } from '../../hooks/useMemberNotes'
import type { MemberNote, MemberNoteFormValues } from '../../types/Member.types'
import { emptyMemberNote, toMemberNoteFormValues, toMemberNoteInput, toMemberNoteUpdateInput } from '../../utils/memberUtils'
import { MEMBER_NOTE_FIELD_LIMITS, memberNoteSchema } from '../../validators/Member.validator'

interface MemberNoteFormProps {
  memberId: number
  /** The note to edit; undefined for an add. */
  note?: MemberNote
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: the date, the optional title and the text. A refused save stays in the form. */
function MemberNoteForm({ memberId, note, pageTitle, onClose }: MemberNoteFormProps) {
  //#region Hooks
  const create = useCreateMemberNote()
  const update = useUpdateMemberNote()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const schema = useMemo(() => memberNoteSchema(), [])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<MemberNoteFormValues>({
    resolver: zodResolver(schema),
    defaultValues: note ? toMemberNoteFormValues(note) : emptyMemberNote(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: MemberNoteFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, note ? await update.mutateAsync(toMemberNoteUpdateInput(note.id, memberId, values)) : await create.mutateAsync(toMemberNoteInput(memberId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MemberNoteFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  const today = todayIsoDate()

  return (
    <Form id="formMemberNote" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="dtpNoteDate" name="noteDate" label="Date" type="date" required autoFocus placeholder="Select date" max={today} />
      <FormTextField control={control} id="txtNoteTitle" name="title" label="Title" placeholder="Enter title" maxLength={MEMBER_NOTE_FIELD_LIMITS.title} />
      <FormTextarea control={control} id="txtaNote" name="notes" label="Note" required placeholder="Enter note" rows={4} maxLength={MEMBER_NOTE_FIELD_LIMITS.notes} />
      <FormRequiredNote id="txtNoteRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveMemberNote" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelMemberNote" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface MemberNoteDialogProps {
  memberId: number
  open: boolean
  /** The id of the note to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add Note" / "Edit Note" of the Notes card (legacy dialog). An edit reads the note from the API first, so the dialog always shows what is stored. */
export function MemberNoteDialog({ memberId, open, editId, pageTitle, onClose }: MemberNoteDialogProps) {
  //#region Hooks
  const existing = useMemberNote(editId)
  const waiting = editId !== undefined && existing.isLoading
  //#endregion

  //#region Render
  return (
    <Modal id="dlgMemberNote" open={open} onClose={onClose} title={editId === undefined ? 'Add Note' : 'Edit Note'}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={editId !== undefined && existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <MemberNoteForm key={editId ?? 0} memberId={memberId} note={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
