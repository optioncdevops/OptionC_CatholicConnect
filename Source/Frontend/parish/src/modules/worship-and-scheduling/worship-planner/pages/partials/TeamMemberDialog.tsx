import { useMemo, useState } from 'react'
import { Check, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRadioGroup, FormRequiredNote, FormSelect, QuickAddButton } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useWorshipTeamUsers } from '../../hooks/useWorshipPlanner'
import type { WorshipMemberDialogValues, WorshipMemberFormRow, WorshipTeamOptions } from '../../types/WorshipPlanner.types'
import { emptyWorshipMember, lookupOptions } from '../../utils/worshipPlannerUtils'
import { WORSHIP_MEMBER_STATUS_OPTIONS, worshipMemberDialogSchema } from '../../validators/WorshipPlanner.validator'
import { WorshipRoleDialog } from './WorshipRoleDialog'

export interface TeamMemberDialogProps {
  serviceId?: number
  /** The row to edit; undefined for an add. */
  row?: WorshipMemberFormRow
  /** The people already in the team (another row cannot take them). */
  takenUserIds: string[]
  options: WorshipTeamOptions
  pageTitle: string
  /** The person may add worship roles (Teams And Roles write right): the + beside Role opens Add Role and selects the new role. */
  canAddRole: boolean
  onSave: (row: WorshipMemberFormRow) => void
  onClose: () => void
}

/**
 * "Add Member" / "Edit Member" (legacy `AddTeams`): the User Role filter (a sign-in role; the people are read from the API for it), the person (an active user
 * of the parish), the worship role and the status. The row is kept in the team form and saved with it.
 */
export function TeamMemberDialog({ serviceId, row, takenUserIds, options, pageTitle, canAddRole, onSave, onClose }: TeamMemberDialogProps) {
  //#region States
  const [roleOpen, setRoleOpen] = useState(false)
  //#endregion

  //#region Form
  const schema = useMemo(() => worshipMemberDialogSchema(takenUserIds), [takenUserIds])
  const { control, handleSubmit, setValue } = useForm<WorshipMemberDialogValues>({ resolver: zodResolver(schema), defaultValues: { ...(row ?? emptyWorshipMember()), loginRoleId: '' } })
  const loginRoleId = useWatch({ control, name: 'loginRoleId' })
  const users = useWorshipTeamUsers(serviceId, toPositiveInt(loginRoleId))
  const people = useMemo(() => {
    const list = lookupOptions(users.data ?? [])
    return row && row.userId !== '' && !list.some((choice) => choice.value === row.userId) ? [...list, { value: row.userId, label: row.userName }] : list
  }, [users.data, row])
  const roles = useMemo(() => lookupOptions(options.roles), [options.roles])
  const loginRoles = useMemo(() => lookupOptions(options.loginRoles), [options.loginRoles])
  //#endregion

  //#region Handlers
  const onValid = (values: WorshipMemberDialogValues) => {
    onSave({
      userId: values.userId,
      userName: people.find((choice) => choice.value === values.userId)?.label ?? values.userName,
      roleId: values.roleId,
      roleName: roles.find((choice) => choice.value === values.roleId)?.label ?? values.roleName,
      status: values.status,
    })
  }

  const onInvalid = (errors: FieldErrors<WorshipMemberDialogValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  /** The new role is in the refetched options: select it. */
  const roleSaved = (roleId: number) => {
    setValue('roleId', idToText(roleId), { shouldDirty: true, shouldValidate: true })
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgTeamMember" open onClose={onClose} title={row ? 'Edit Member' : 'Add Member'}>
      <Form id="formTeamMember" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        <FormSelect control={control} id="ddlMemberLoginRole" name="loginRoleId" label="User Role" placeholder="All" options={loginRoles} hint="Choose a sign-in role to narrow the list of people." />
        <FormSelect control={control} id="ddlMemberUser" name="userId" label="Name" required placeholder={users.isLoading ? 'Loading people' : 'Select name'} options={people} />
        <FormSelect control={control} id="ddlMemberRole" name="roleId" label="Role" required placeholder="Select role" options={roles}
          actionButton={canAddRole ? <QuickAddButton id="ibtnAddWorshipRole" label="Add Role" onClick={() => { setRoleOpen(true) }} /> : undefined} />
        <FormRadioGroup control={control} id="rdoMemberStatus" name="status" legend="Status" required inline options={[...WORSHIP_MEMBER_STATUS_OPTIONS]} />
        <FormRequiredNote id="txtMemberRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Check} />} id="btnSaveTeamMember" type="submit" variant="primary">Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelTeamMember" variant="outline" onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
      {roleOpen && <WorshipRoleDialog pageTitle={pageTitle} onSaved={roleSaved} onClose={() => { setRoleOpen(false) }} />}
    </Modal>
  )
  //#endregion
}