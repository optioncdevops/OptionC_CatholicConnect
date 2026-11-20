import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveWorshipRole } from '../../hooks/useWorshipPlanner'
import type { WorshipRole, WorshipRoleFormValues } from '../../types/WorshipPlanner.types'
import { WORSHIP_FIELD_LIMITS, worshipRoleSchema } from '../../validators/WorshipPlanner.validator'

export interface WorshipRoleDialogProps {
  /** The role to rename; undefined for an add. */
  role?: WorshipRole
  pageTitle: string
  onClose: () => void
}

/** "Add Role" / "Edit Role" (legacy `AddRoles`): the name, unique in the parish (T-1 fixed), saved at once. */
export function WorshipRoleDialog({ role, pageTitle, onClose }: WorshipRoleDialogProps) {
  //#region Hooks
  const save = useSaveWorshipRole()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<WorshipRoleFormValues>({ resolver: zodResolver(worshipRoleSchema), defaultValues: { name: role?.name ?? '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: WorshipRoleFormValues) => {
    try {
      notify.result(pageTitle, await save.mutateAsync({ id: role?.id ?? 0, name: values.name.trim() }))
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