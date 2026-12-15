import { useImperativeHandle, useMemo, useState, type ReactNode, type Ref } from 'react'
import { ArrowDown, ArrowUp, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSection, FormTextField, FormTextarea } from '@app/components/form'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useDeleteRegistrationQuestion, useSaveRegistrationForm } from '../../hooks/useRegistration'
import type { RegistrationForm, RegistrationFormValues, RegistrationQuestionFormValues, RegistrationSectionHandle } from '../../types/Registration.types'
import { toFormInput, toFormValues, toInputTypeOptions } from '../../utils/registrationUtils'
import { REGISTRATION_FIELD_LIMITS, registrationFormSchema } from '../../validators/Registration.validator'
import { QuestionModal } from './QuestionModal'

export interface RegistrationFormEditorProps {
  eventId: number
  form: RegistrationForm
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** True for the box that draws the required-field note (the other one does not, so it shows once). */
  active: boolean
  /** The page's hold on this box: its Save, its Cancel and its unsaved changes. */
  handleRef: Ref<RegistrationSectionHandle>
  /** The registration settings fields (enable, most registrations, period), drawn at the top of the Registration section, above the form title. */
  leading?: ReactNode
  /** The sections that follow Questions in the same panel (tickets, discounts), each with its own section title. */
  sections?: readonly { id: string; title: string; body: ReactNode }[]
  /** An information note drawn inside the first section, above the fields (the lock notice). */
  note?: ReactNode
  /** The last part of the panel: the Save and Cancel bar of the page (rule F-21). */
  footer?: ReactNode
}

/** A question waiting for the delete confirmation: its place in the editor, its id (0 for a row not saved yet) and its text. */
interface PendingDelete {
  index: number
  questionId: number
  label: string
}

/** The text of the delete confirmation: a saved question is deleted at once, a new row (not saved yet) is only taken out of the form; a row without a text is named as the new question. */
const deleteMessage = (pending: PendingDelete): string => {
  return pending.questionId > 0 ? 'Are you sure to delete this Question? This cannot be undone.' : 'Are you sure to delete this Question? It is not saved yet and is removed from the form.'
}

/**
 * The registration form of the event: the title, the description and the custom questions (field name, input type, input values of a radio button
 * or a dropdown, required), in their order. Save sends the whole form (a question removed here is removed by the save); the trash icon of a saved
 * question deletes it at once after a confirmation, a new row (not saved yet) is only taken out of the form, also after a confirmation. A saved question keeps its database id (`questionId`, 0 for a new row); the order of the
 * form is the order of the rows, which the API turns into the sort order.
 */
export function RegistrationFormEditor({ eventId, form, canChange, pageTitle, active, handleRef, leading, sections, note, footer }: RegistrationFormEditorProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveRegistrationForm()
  const removeQuestion = useDeleteRegistrationQuestion()
  //#endregion

  //#region Functions
  /** The questions are read only once the event has attendees (the title and the description stay editable). */
  const canEditQuestions = canChange && !form.hasRegistrations
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [toDelete, setToDelete] = useState<PendingDelete | null>(null)
  const [editing, setEditing] = useState<{ kind: 'add' } | { kind: 'edit'; index: number } | null>(null)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty } } = useForm<RegistrationFormValues>({
    resolver: zodResolver(registrationFormSchema),
    defaultValues: toFormValues(form),
  })
  const goToList = () => { void navigate('/events') }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  const { fields, append, update, remove, move } = useFieldArray({ control, name: 'questions' })
  const questions = useWatch({ control, name: 'questions' })
  //#endregion

  //#region Functions
  const isFull = fields.length >= REGISTRATION_FIELD_LIMITS.questions
  //#endregion

  //#region Handlers
  const onValid = async (values: RegistrationFormValues): Promise<boolean> => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ eventId, input: toFormInput(values) }))
      return true
    } catch (e) {
      setFormError(errorMessage(e))
      return false
    }
  }

  const onInvalid = (errors: FieldErrors<RegistrationFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  useImperativeHandle(handleRef, () => ({
    save: () => (canChange ? new Promise<boolean>((resolve) => { void handleSubmit((values) => onValid(values).then(resolve), (errors) => { onInvalid(errors); resolve(false) })() }) : Promise.resolve(true)),
    isDirty: () => isDirty,
    requestLeave: guard.requestLeave,
  }))

  const askRemove = (index: number) => {
    const question = questions[index]
    if (!question) return
    setToDelete({ index, questionId: question.questionId, label: question.label.trim() })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    // A row that was never saved is only taken out of the editor: there is nothing to delete on the server.
    if (toDelete.questionId <= 0) {
      remove(toDelete.index)
      setToDelete(null)
      return
    }
    removeQuestion.mutate({ eventId, id: toDelete.questionId }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        remove(toDelete.index)
        setToDelete(null)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Functions
  const typeLabels = useMemo(() => new Map(toInputTypeOptions().map((option) => [option.value, option.label])), [])
  const rows = questions.map((question, index) => ({ index, question }))
  const columns: ColumnDef<{ index: number; question: RegistrationQuestionFormValues }>[] = [
    ...(canEditQuestions
      ? [actionsColumn<{ index: number; question: RegistrationQuestionFormValues }>((row) => [
        { key: 'edit', id: 'menuItemEditQuestion', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing({ kind: 'edit', index: row.index }) } },
        { key: 'delete', id: 'menuItemDeleteQuestion', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { askRemove(row.index) } },
        { key: 'up', id: 'menuItemMoveQuestionUp', label: 'Move Up', icon: <Icon as={ArrowUp} />, disabled: row.index === 0, onSelect: () => { move(row.index, row.index - 1) } },
        { key: 'down', id: 'menuItemMoveQuestionDown', label: 'Move Down', icon: <Icon as={ArrowDown} />, disabled: row.index === questions.length - 1, onSelect: () => { move(row.index, row.index + 1) } },
      ])]
      : []),
    { id: 'label', header: 'Field Name', accessorFn: (row) => row.question.label, enableSorting: false },
    { id: 'inputType', header: 'Input Type', accessorFn: (row) => typeLabels.get(row.question.inputType) ?? '', enableSorting: false },
    { id: 'options', header: 'Input Values', accessorFn: (row) => row.question.options, enableSorting: false },
    { id: 'isRequired', header: 'Required', accessorFn: (row) => (row.question.isRequired ? 'Yes' : 'No'), enableSorting: false },
  ]

  const saveQuestion = (question: RegistrationQuestionFormValues) => {
    if (editing?.kind === 'edit') update(editing.index, question)
    else append(question)
    setEditing(null)
  }
  //#endregion

  //#region Render
  return (
    <Form id="formRegistration" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} note={note}>
      <Show when={active}>
        <FormRequiredNote id="txtRegistrationRequiredNote" />
      </Show>
      <FormSection id="sectionRegistrationForm" title="Registration">
        {leading}
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtRegistrationTitle" name="title" label="Form Title" required autoFocus placeholder="Enter form title" maxLength={REGISTRATION_FIELD_LIMITS.title} disabled={!canChange} autoComplete="off" />
          <FormTextarea control={control} id="txtaRegistrationDescription" name="description" label="Form Description" placeholder="Enter form description" maxLength={REGISTRATION_FIELD_LIMITS.description} showCount rows={2} disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionRegistrationQuestions" title="Questions">
        <SecondaryCard
          actions={
            <Show when={canEditQuestions}>
              <Button id="btnAddQuestion" size="sm" startIcon={<Icon as={Plus} />} disabled={isFull} onClick={() => { setEditing({ kind: 'add' }) }}>Add Question</Button>
            </Show>
          }
        >
          <Stack gap={4}>
            <Show when={isFull && canEditQuestions}>
              <Text id="txtRegistrationQuestionLimit" tone="muted">{`The form has reached the limit of ${String(REGISTRATION_FIELD_LIMITS.questions)} questions. Delete one to add another.`}</Text>
            </Show>
            <DataTable
              id="tblRegistrationQuestions"
              columns={columns}
              data={rows}
              getRowId={(row) => String(row.index)}
              searchable={false}
              columnMenu={false}
              embedded
              exportFileName="registration-questions"
              emptyTitle="No Questions Yet"
              emptyDescription="First name, last name and email are asked automatically, so add only the extra questions you need."
            />
          </Stack>
        </SecondaryCard>
      </FormSection>

      {sections?.map((section) => <FormSection key={section.id} id={section.id} title={section.title}>{section.body}</FormSection>)}
      {footer}

      <Show when={editing !== null}>
        <QuestionModal
          question={editing?.kind === 'edit' ? questions[editing.index] : undefined}
          otherLabels={questions.filter((_, index) => editing?.kind !== 'edit' || index !== editing.index).map((question) => question.label)}
          pageTitle={pageTitle}
          onSave={saveQuestion}
          onClose={() => { setEditing(null) }}
        />
      </Show>

      <ConfirmDialog id="dlgDiscardRegistrationForm" {...guard.dialogProps} />

      <ConfirmDialog
        id="dlgDeleteRegistrationQuestion"
        open={toDelete !== null}
        title="Delete Question"
        message={toDelete ? deleteMessage(toDelete) : ''}
        recordName={toDelete ? toDelete.label || 'New Question' : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={removeQuestion.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Form>
  )
  //#endregion
}
