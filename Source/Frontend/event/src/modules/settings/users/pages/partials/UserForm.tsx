import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateUser, useUpdateUser, useUserRoles } from '../../hooks/useUsers'
import type { StaffUser, UserFormValues } from '../../types/User.types'
import { USER_LIST_PATH, emptyUser, toCreateInput, toFormValues, toRoleOptions, toUpdateInput } from '../../utils/userUtils'
import { PASSWORD_HINT, USER_FIELD_LIMITS, userSchema } from '../../validators/User.validator'

export interface UserFormProps {
  /** The user to edit; `null` for an add. */
  user: StaffUser | null
  /** False for a Read Only role or a member of another organisation: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The user form, one for an add and an edit: first and last name, e-mail, phone, the role (a role of the organisation; the signed-in user cannot change his own) and, for an add, the first password with its confirmation. The e-mail is the sign-in name
 * and never changes after the add; the password of an existing user is set from the list (Set Password). A saved user returns to the list. The API checks every rule again
 * (an e-mail that already has an account is refused and never taken over).
 */
export function UserForm({ user, canChange, pageTitle }: UserFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateUser()
  const update = useUpdateUser()
  const roles = useUserRoles()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isNew = user === null
  const schema = useMemo(() => userSchema(isNew), [isNew])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<UserFormValues>({
    resolver: zodResolver(schema),
    defaultValues: user ? toFormValues(user) : emptyUser(),
  })
  //#endregion

  //#region Functions
  const editable = canChange && (user === null || user.isHomeOrganization)
  const roleOptions = useMemo(() => toRoleOptions(roles.data ?? []), [roles.data])
  const ownRole = user?.isCurrentUser === true
  const goToList = () => { void navigate(USER_LIST_PATH) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: UserFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, user ? await update.mutateAsync({ id: user.userId, input: toUpdateInput(values) }) : await create.mutateAsync(toCreateInput(values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<UserFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formUser" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtUserRequiredNote" />
      <FormSection id="sectionUser" title="User">
        <FormGrid cols={4}>
          <FormTextField control={control} id="txtUserFirstName" name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={USER_FIELD_LIMITS.name} disabled={!editable} />
          <FormTextField control={control} id="txtUserLastName" name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={USER_FIELD_LIMITS.name} disabled={!editable} />
          <FormTextField control={control} id="txtUserEmail" name="email" label="Email" type="email" required={isNew} placeholder="Enter email" maxLength={USER_FIELD_LIMITS.email} disabled={!isNew || !editable} />
          <FormTextField control={control} id="txtUserPhone" name="phone" label="Phone Number" type="tel" placeholder="Enter phone number" inputFormat="phone" disabled={!editable} />
          <FormSelect control={control} id="ddlUserRole" name="roleId" label="Role" required clearable={false} placeholder="Select role" options={roleOptions} disabled={!editable || ownRole} />
          <Show when={isNew}>
            <FormTextField control={control} id="txtUserPassword" name="password" label="Password" type="password" required autoComplete="new-password" placeholder="Enter password" maxLength={USER_FIELD_LIMITS.passwordMax} hint={PASSWORD_HINT} />
            <FormTextField control={control} id="txtUserConfirmPassword" name="confirmPassword" label="Confirm Password" type="password" required autoComplete="new-password" placeholder="Enter password again" maxLength={USER_FIELD_LIMITS.passwordMax} />
          </Show>
        </FormGrid>
      </FormSection>
      <FormActions>
        <Show when={editable}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveUser" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelUser" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardUser" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
