import { useState, type ReactNode } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { NoteFormValues } from '../../types/Applicant.types'
import { EMPTY_NOTE } from '../../utils/applicantUtils'
import { HIRING_LIMITS, noteSchema, optionalNoteSchema } from '../../validators/Applicant.validator'

export interface NoteModalProps {
  /** The dialog id (`dlgChangeApplicantStatus`); the form, note and buttons derive their ids from `idName`. */
  id: string
  /** The PascalCase purpose of the ids (`ChangeApplicantStatus` -> `formChangeApplicantStatus`, `txtaChangeApplicantStatusNote`). */
  idName: string
  open: boolean
  title: string
  description?: string
  /** The note is required (Add Note) or optional (a status change, a cancel). */
  required: boolean
  /** The note's hint (sentence case). */
  hint?: string
  submitLabel: string
  submitIcon: ReactNode
  submitTone?: 'primary' | 'danger'
  pageTitle: string
  /**
   * Runs the action. It resolves when the dialog may close (the caller showed its toast) and throws to keep the dialog open with the API's message.
   */
  onSubmit: (values: NoteFormValues) => Promise<void>
  onClose: () => void
}

type NoteFormProps = Omit<NoteModalProps, 'id' | 'open' | 'title' | 'description'>

/** The note and the two buttons; a refused action stays in the dialog with the API's message. */
function NoteForm({ idName, required, hint, submitLabel, submitIcon, submitTone = 'primary', pageTitle, onSubmit, onClose }: NoteFormProps) {
  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<NoteFormValues>({ resolver: zodResolver(required ? noteSchema : optionalNoteSchema), defaultValues: EMPTY_NOTE })
  //#endregion

  //#region Handlers
  const onValid = async (values: NoteFormValues) => {
    setFormError(undefined)
    try {
      await onSubmit(values)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<NoteFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id={`form${idName}`} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormTextarea control={control} id={`txta${idName}Note`} name="note" label="Note" hint={hint} rows={4} maxLength={HIRING_LIMITS.note} showCount required={required} placeholder="Enter note" />
      <Show when={required}>
        <FormRequiredNote id={`txt${idName}RequiredNote`} placement="inline" />
      </Show>
      <FormActions variant="inline">
        <Button startIcon={submitIcon} id={`btnConfirm${idName}`} type="submit" variant={submitTone} loading={isSubmitting}>{submitLabel}</Button>
        <Button startIcon={<Icon as={X} />} id={`btnCancel${idName}`} variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** A dialog with one note (a status change with its optional note, Add Note, Cancel Interview). Used only by Applicant Details. */
export function NoteModal({ id, open, title, description, onClose, ...rest }: NoteModalProps) {
  //#region Render
  return (
    <Modal id={id} open={open} onClose={onClose} title={title} description={description}>
      {open ? <NoteForm key={title} onClose={onClose} {...rest} /> : null}
    </Modal>
  )
  //#endregion
}
