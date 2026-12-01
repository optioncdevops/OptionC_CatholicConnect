import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateRole, useRoleRow, useUpdateRole } from '../../hooks/useRoleDetails'
import type { RoleFormValues, RoleRow } from '../../types/Role.types'
import { emptyRole, toFormValues, toInput, toUpdateInput } from '../../utils/roleUtils'
import { ROLE_FIELD_LIMITS, roleSchema } from '../../validators/Role.validator'

interface RoleFormProps {
  /** The role to edit; undefined for an add. */
  row?: RoleRow
  pageTitle: string
  onClose: () => void
}

/** The one field of the dialog: the role name. A refused save (a duplicate name, a system role) stays in the form. */
function RoleForm({ row, pageTitle, onClose }: RoleFormProps) {
  //#region Hooks
  const create = useCreateRole()
  const update = useUpdateRole()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<RoleFormValues>({
    resolver: zodResolver(roleSchema),
    defaultValues: row ? toFormValues(row) : emptyRole(),
  })
  //#endregion

  //#region Handlers
  const onValid = async (values: RoleFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, row ? await update.mutateAsync(toUpdateInput(row.id, values)) : await create.mutateAsync(toInput(values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<RoleFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formRole" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField
        id="txtRoleName"
        control={control}
        name="name"
        label="Role Name"
        placeholder="Enter role name"
        required
        maxLength={ROLE_FIELD_LIMITS.name}
        autoFocus
        autoComplete="off"
      />
      <FormRequiredNote id="txtRoleRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveRole" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelRole" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

export interface RoleModalProps {
  open: boolean
  /** The id of the role to edit; undefined for an add. */
  editId?: number
  pageTitle: string
  onClose: () => void
}

/** "Add Role" / "Edit Role". An edit reads the role from the API first, so the form always shows what is stored. */
export function RoleModal({ open, editId, pageTitle, onClose }: RoleModalProps) {
  //#region Hooks
  const existing = useRoleRow(editId)
  const waiting = editId !== undefined && existing.isLoading
  //#endregion

  //#region Render
  return (
    <Modal id="dlgRole" open={open} onClose={onClose} title={editId === undefined ? 'Add Role' : 'Edit Role'}>
      <Show when={waiting}>
        <PageSpinner />
      </Show>
      <Show when={editId !== undefined && existing.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
      </Show>
      <Show when={!waiting && (editId === undefined || existing.data)}>
        <RoleForm key={String(editId ?? 0)} row={existing.data} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Modal>
  )
  //#endregion
}
