import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateRole, useUpdateRole } from '../../hooks/useRoles'
import type { OrganizationRole, RoleFormValues } from '../../types/Role.types'
import { emptyRole, toFormValues, toRoleInput } from '../../utils/roleUtils'
import { ROLE_FIELD_LIMITS, roleSchema } from '../../validators/Role.validator'

export interface RoleModalProps {
  /** The role to edit or view; `null` for an add. */
  role: OrganizationRole | null
  /** False for a Read Only role: the field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
  /** Closes the dialog (after a save, or Cancel). */
  onClose: () => void
}

/** The field of the dialog: the role name. A refused save (a name already used) stays in the form. */
function RoleForm({ role, canChange, pageTitle, onClose }: RoleModalProps) {
  //#region Hooks
  const create = useCreateRole()
  const update = useUpdateRole()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<RoleFormValues>({
    resolver: zodResolver(roleSchema),
    defaultValues: role ? toFormValues(role) : emptyRole(),
  })
  const guard = useUnsavedChangesGuard(isDirty, onClose)
  //#endregion

  //#region Handlers
  const onValid = async (values: RoleFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, role ? await update.mutateAsync({ id: role.roleId, input: toRoleInput(values) }) : await create.mutateAsync(toRoleInput(values)))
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
      <FormRequiredNote id="txtRoleRequiredNote" placement="inline" />
      <FormTextField control={control} id="txtRoleName" name="roleName" label="Role Name" required autoFocus placeholder="Enter role name" maxLength={ROLE_FIELD_LIMITS.name} disabled={!canChange} />
      <FormActions variant="inline">
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveRole" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelRole" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardRole" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}

/** "Add Role" / "Edit Role" / "View Role" dialog on the Roles list. */
export function RoleModal({ role, canChange, pageTitle, onClose }: RoleModalProps) {
  const title = role === null ? 'Add Role' : canChange ? 'Edit Role' : 'View Role'
  return (
    <Modal id="dlgRole" open onClose={onClose} title={title}>
      <RoleForm role={role} canChange={canChange} pageTitle={pageTitle} onClose={onClose} />
    </Modal>
  )
}
