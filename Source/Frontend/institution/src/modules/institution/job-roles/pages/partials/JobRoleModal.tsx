import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormSwitch, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useCreateJobRole, useJobRoleCategories, useJobRoleRow, useUpdateJobRole } from '../../hooks/useJobRoles'
import type { JobRoleFormValues, JobRoleRow } from '../../types/JobRole.types'
import { emptyJobRole, toJobRoleFormValues, toJobRoleInput } from '../../utils/jobRoleUtils'
import { JOB_ROLE_FIELD_LIMITS, jobRoleSchema } from '../../validators/JobRole.validator'

interface JobRoleFormProps {
  /** The role to edit; undefined for an add. */
  row?: JobRoleRow
  pageTitle: string
  onClose: () => void
}

/** The fields of the dialog: name, category, display order and active. A seeded role keeps its system code when renamed. A refused save stays in the form. */
function JobRoleForm({ row, pageTitle, onClose }: JobRoleFormProps) {
  //#region Hooks
  const categories = useJobRoleCategories()
  const create = useCreateJobRole()
  const update = useUpdateJobRole()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<JobRoleFormValues>({
    resolver: zodResolver(jobRoleSchema),
    defaultValues: row ? toJobRoleFormValues(row) : emptyJobRole(),
  })
  const categoryOptions = useMemo(() => (categories.data ?? []).map((item) => ({ value: idToText(item.id), label: item.name })), [categories.data])
  //#endregion

  //#region Handlers
  const onValid = async (values: JobRoleFormValues) => {
    setFormError(undefined)
    try {
      const input = toJobRoleInput(values)
      notify.result(pageTitle, row ? await update.mutateAsync({ ...input, id: row.id }) : await create.mutateAsync(input))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<JobRoleFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formJobRole" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={categories.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(categories.error)}</Alert>
      </Show>
      <Show when={row?.systemCode}>
        <Alert tone="info" title="Seeded Role">{`This role keeps its system code ${row?.systemCode ?? ''} when it is renamed.`}</Alert>
      </Show>
      <FormGrid cols={2}>
        <FormTextField id="txtJobRoleName" control={control} name="name" label="Name" required autoFocus placeholder="Enter name" maxLength={JOB_ROLE_FIELD_LIMITS.name} autoComplete="off" />
        <FormSelect id="ddlJobRoleCategory" control={control} name="roleCategoryId" label="Category" required placeholder="Select category" searchable={false} loading={categories.isLoading} options={categoryOptions} />
        <FormTextField id="txtJobRoleDisplayOrder" control={control} name="displayOrder" label="Display Order" required placeholder="Enter display order" inputMode="numeric" maxLength={JOB_ROLE_FIELD_LIMITS.displayOrderDigits} />
        <FormSwitch id="chkJobRoleActive" control={control} name="isActive" label="Active" description="Only active roles are offered on the staff form." />
      </FormGrid>
      <FormRequiredNote id="txtJobRoleRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveJobRole" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelJobRole" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface JobRoleModalProps {
  open: boolean
  /** The id of the role to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** Add Job Role / Edit Job Role. An edit reads the role from the API first, so the form always shows what is stored. */
export function JobRoleModal({ open, editId, pageTitle, onClose }: JobRoleModalProps) {
  //#region Hooks
  const existing = useJobRoleRow(editId)
  const waiting = editId !== undefined && existing.isLoading
  //#endregion

  //#region Render
  return (
    <Modal id="dlgJobRole" open={open} onClose={onClose} title={editId === undefined ? 'Add Job Role' : 'Edit Job Role'} size="lg">
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={editId !== undefined && existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <JobRoleForm key={String(editId ?? 0)} row={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
