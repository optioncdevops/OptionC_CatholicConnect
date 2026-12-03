import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField, Select } from '@app/components/form'
import { Row, Show } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Modal, PageSpinner } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateTask, useTaskForm, useUpdateTask } from '../../hooks/useChecklist'
import type { ChecklistForm, ChecklistFormValues } from '../../types/Checklist.types'
import { TASK_STATUS_OPTIONS, dueDateValue, emptyTask, toFormValues, toInput, toAssigneeOptions, toLookupOptions } from '../../utils/checklistUtils'
import { CHECKLIST_FIELD_LIMITS, taskSchema } from '../../validators/Checklist.validator'

/** The value of the Completed entry of the status select (not a stored status). */
const COMPLETED_VALUE = 'completed'

interface TaskFormProps {
  eventId: number
  form: ChecklistForm
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: task name, due date, category, assigned user, task status (Completed is one of its entries). A refused save stays in the form. */
function TaskForm({ eventId, form, canChange, pageTitle, onClose }: TaskFormProps) {
  //#region Hooks
  const create = useCreateTask()
  const update = useUpdateTask()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const task = form.task
  const schema = useMemo(() => taskSchema(form.eventStartDate, form.eventEndDate, dueDateValue(task)), [form.eventStartDate, form.eventEndDate, task])
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<ChecklistFormValues>({
    resolver: zodResolver(schema),
    defaultValues: task ? toFormValues(task) : emptyTask(),
  })
  const [taskStatus, isCompleted] = useWatch({ control, name: ['taskStatus', 'isCompleted'] })
  const guard = useUnsavedChangesGuard(isDirty, onClose)
  //#endregion

  //#region Functions
  const categoryOptions = useMemo(() => toLookupOptions(form.categories), [form.categories])
  const assigneeOptions = useMemo(() => toAssigneeOptions(form.contacts, form.users), [form.contacts, form.users])
  // Completed is one more entry of the status list; it sets the completed flag and leaves the stored status as it was.
  const statusOptions = useMemo(() => [...TASK_STATUS_OPTIONS, { value: COMPLETED_VALUE, label: 'Completed' }], [])
  const changeStatus = (value: string | null) => {
    if (value === null) return
    if (value === COMPLETED_VALUE) {
      setValue('isCompleted', true, { shouldDirty: true })
      return
    }
    setValue('taskStatus', value, { shouldDirty: true })
    setValue('isCompleted', false, { shouldDirty: true })
  }
  //#endregion

  //#region Handlers
  const onValid = async (values: ChecklistFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, task ? await update.mutateAsync({ eventId, id: task.id, input: toInput(values) }) : await create.mutateAsync({ eventId, input: toInput(values) }))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ChecklistFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formTask" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Row justify="end">
        <FormRequiredNote id="txtTaskRequiredNote" placement="inline" />
      </Row>
      <FormGrid cols={3}>
        <FormTextField control={control} id="txtTaskTitle" name="title" label="Task Name" required autoFocus placeholder="Enter task name" maxLength={CHECKLIST_FIELD_LIMITS.title} disabled={!canChange} />
        <FormTextField control={control} id="dtpTaskDueDate" name="dueDate" label="Due Date" type="date" placeholder="Select due date" min={isoDatePart(form.eventStartDate) || undefined} max={isoDatePart(form.eventEndDate) || undefined} hint="Between the start and end dates of the event." disabled={!canChange} />
        <FormSelect control={control} id="ddlTaskCategory" name="categoryId" label="Category" placeholder="Select category" options={categoryOptions} disabled={!canChange} />
        <FormSelect control={control} id="ddlTaskAssignee" name="assignee" label="Assigned To" placeholder="Select contact or user" options={assigneeOptions} disabled={!canChange} />
        <Select id="ddlTaskStatus" label="Task Status" clearable={false} options={statusOptions} value={isCompleted ? COMPLETED_VALUE : taskStatus} onChange={changeStatus} disabled={!canChange} />
      </FormGrid>
      <FormActions variant="centered">
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveTask" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelTask" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardTask" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}

export interface TaskModalProps {
  eventId: number
  /** The id of the task to edit or view; undefined for an add. */
  taskId?: number
  canChange: boolean
  pageTitle: string
  onClose: () => void
}

/** "Add Task" / "Edit Task" / "View Task" as a dialog in the middle of the page. It reads the task, the categories and the users from the API first, so the form always shows what is stored. */
export function TaskModal({ eventId, taskId, canChange, pageTitle, onClose }: TaskModalProps) {
  //#region Hooks
  const existing = useTaskForm(eventId, taskId ?? 0)
  //#endregion

  //#region Render
  const title = taskId === undefined ? 'Add Task' : canChange ? 'Edit Task' : 'View Task'
  return (
    <Modal id="dlgTask" open onClose={onClose} title={title} size="xl">
      <Show when={existing.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      {existing.data ? <TaskForm key={existing.data.task?.id ?? 0} eventId={eventId} form={existing.data} canChange={canChange} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}
