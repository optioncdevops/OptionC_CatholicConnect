import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Save, ShieldCheck, UserRound, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormCheckbox, FormCheckboxGroup, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddStaff, useStaff, useUpdateStaff } from '../../hooks/useStaff'
import type { StaffFormValues } from '../../types/Staff.types'
import { GROUP_OPTIONS, ROLE_OPTIONS, roleLabel, toStaffAddInput, toStaffFormValues, toStaffUpdateInput } from '../../utils/staffUtils'
import { USER_DETAILS_TITLE } from '../../utils/seminariansUtils'
import { STAFF_FIELD_LIMITS, staffSchema } from '../../validators/Staff.validator'

export interface StaffFormModalProps {
  open: boolean
  /** The id of the staff member to edit, or null to add one. */
  staffId: number | null
  onClose: () => void
}

/**
 * Add Staff / Edit Staff (a drawer): the name, the e-mail (fixed once added) and, for a person with no account yet, a first password; the role, the permission groups of
 * an Admin, the separate Confidential Documents right, and the dates of the access. A religious assigned by a congregation arrives without a role; the Admin gives it here.
 * Seminary API: `Staff/GetStaff`, `Staff/SaveStaff`, `Staff/UpdateStaff`.
 */
export function StaffFormModal({ open, staffId, onClose }: StaffFormModalProps) {
  //#region Hooks
  const { data: staff, isFetching } = useStaff(open ? staffId : null)
  const add = useAddStaff()
  const update = useUpdateStaff()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const editing = staffId !== null
  const title = editing ? (staff && roleLabel(staff) === '' ? 'Give Role' : 'Edit Staff') : 'Add Staff'
  const saving = add.isPending || update.isPending
  const { control, handleSubmit, reset } = useForm<StaffFormValues>({ resolver: zodResolver(staffSchema), mode: 'onBlur', defaultValues: toStaffFormValues(undefined) })
  const roles = useWatch({ control, name: 'roles' })
  const confidential = useWatch({ control, name: 'confidential' })
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset(toStaffFormValues(editing ? staff : undefined))
      setError(undefined)
    }
  }, [open, editing, staff, reset])
  //#endregion

  //#region Handlers
  const report = {
    onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(USER_DETAILS_TITLE, result); onClose() },
    onError: (e: unknown) => { setError(errorMessage(e)) },
  }
  const submit = handleSubmit((values) => {
    setError(undefined)
    if (staffId === null) add.mutate(toStaffAddInput(values), report)
    else update.mutate(toStaffUpdateInput(staffId, values), report)
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgStaff"
      open={open}
      onClose={onClose}
      title={title}
      description={editing ? staff?.email : 'A person already in the portal keeps their own password; a new person needs one.'}
      placement="right"
      size="lg"
      footer={(
        <>
          <Button id="btnSaveStaff" type="submit" form="formStaff" startIcon={<Icon as={Save} />} loading={saving} disabled={editing && isFetching}>Save</Button>
          <Button id="btnCancelStaff" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formStaff" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={title}>
        <FormRequiredNote id="txtStaffRequiredNote" placement="inline" />
        <FormSection id="sectionStaffPerson" title="Person" icon={<Icon as={UserRound} />} level="secondary">
          <FormGrid cols={2}>
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" placeholder="Enter first name" maxLength={STAFF_FIELD_LIMITS.name} autoFocus required />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" placeholder="Enter last name" maxLength={STAFF_FIELD_LIMITS.name} required />
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={STAFF_FIELD_LIMITS.email} disabled={editing} required />
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" maxLength={STAFF_FIELD_LIMITS.phone} />
            <Show when={!editing}>
              <FormTextField control={control} id="txtPassword" name="password" label="Password" type="password" placeholder="Enter password" maxLength={STAFF_FIELD_LIMITS.passwordMax} hint="Needed only when this e-mail has no account yet." />
            </Show>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionStaffRole" title="Role And Rights" icon={<Icon as={ShieldCheck} />} level="secondary">
          <FormGrid cols={2}>
            <FormCheckboxGroup control={control} id="chkRoles" name="roles" legend="Role" options={ROLE_OPTIONS} required />
            <Show when={roles.includes('Admin')}>
              <FormCheckboxGroup control={control} id="chkPermissionGroups" name="groups" legend="Permission Groups" options={GROUP_OPTIONS} />
            </Show>
            <FormSpan>
              <FormCheckbox control={control} id="chkConfidential" name="confidential" label="Confidential Documents Right" hint="Separate from the role; off by default." />
            </FormSpan>
            <Show when={confidential}>
              <FormSpan>
                <Alert tone="warning" title="Confidential Documents">This person will open psychological reports. Every view is written to the Audit Log.</Alert>
              </FormSpan>
            </Show>
            <FormTextField control={control} id="dtpStartDate" name="startDate" label="Start Date" type="date" placeholder="Select start date" required />
            <FormTextField control={control} id="dtpEndDate" name="endDate" label="End Date" type="date" placeholder="Select end date" hint="Access ends on this date." />
          </FormGrid>
        </FormSection>
      </Form>
    </Modal>
  )
  //#endregion
}
