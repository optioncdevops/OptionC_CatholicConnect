import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateWorshipRole, useSaveWorshipRole } from '../../hooks/useWorshipPlanner'
import type { WorshipRole, WorshipRoleFormValues } from '../../types/WorshipPlanner.types'
import { WORSHIP_FIELD_LIMITS, worshipRoleSchema } from '../../validators/WorshipPlanner.validator'

export interface WorshipRoleDialogProps {
  /** The role to rename; undefined for an add. */
  role?: WorshipRole
  pageTitle: string
  /** Called with the id of a new role once the role lists are fetched again (the + of the Add Member dialog selects it); given, the dialog only adds and leaves the team being edited as it is. */
  onSaved?: (id: number) => void
  onClose: () => void
}

/** "Add Role" / "Edit Role" (legacy `AddRoles`): the name, unique in the parish (T-1 fixed), saved at once. */
export function WorshipRoleDialog({ role, pageTitle, onSaved, onClose }: WorshipRoleDialogProps) {
  //#region Hooks
  const save = useSaveWorshipRole()
  const create = useCreateWorshipRole()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<WorshipRoleFormValues>({ resolver: zodResolver(worshipRoleSchema), defaultValues: { name: role?.name ?? '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: WorshipRoleFormValues) => {
    try {
      const name = values.name.trim()
      const result = onSaved === undefined ? await save.mutateAsync({ id: role?.id ?? 0, name }) : await create.mutateAsync(name)
      notify.result(pageTitle, result)
      if (result.data !== null) onSaved?.(result.data)
      onClose()
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }

  const onInvalid = (errors: FieldErrors<WorshipRoleFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgWorshipRole" open onClose={onClose} title={role ? 'Edit Role' : 'Add Role'}>
      <Form id="formWorshipRole" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormTextField control={control} id="txtWorshipRoleName" name="name" label="Role" required autoFocus placeholder="Enter role" maxLength={WORSHIP_FIELD_LIMITS.roleName} />
        <FormRequiredNote id="txtWorshipRoleRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveWorshipRole" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelWorshipRole" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}