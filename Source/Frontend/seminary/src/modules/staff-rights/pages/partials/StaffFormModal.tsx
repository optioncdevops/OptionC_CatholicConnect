import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Save, ShieldCheck, UserRound, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormCheckbox, FormCheckboxGroup, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDirectory, useSaveStaff } from '../../hooks/useStaffRights'
import type { StaffFormValues, StaffRow } from '../../types/StaffRights.types'
import { GROUP_OPTIONS, ROLE_OPTIONS, TITLE_OPTIONS, directoryOptions, toStaffFormValues, toStaffInput } from '../../utils/staffRightsUtils'
import { STAFF_FIELD_LIMITS, staffSchema } from '../../validators/StaffRights.validator'

export interface StaffFormModalProps {
  open: boolean
  /** The staff member to edit, or null to add one. */
  staff: StaffRow | null
  onClose: () => void
}

/**
 * Add Staff / Edit Staff (a drawer): pick a person already in Catholic Connect or type the name, give the role, the permission groups of an Admin, the
 * separate Confidential Documents right, and the dates of the access. A religious assigned by a congregation arrives without a role; the Admin gives it here.
 */
export function StaffFormModal({ open, staff, onClose }: StaffFormModalProps) {
  //#region Hooks
  const { data: people = [] } = useDirectory()
  const save = useSaveStaff()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  //#endregion

  //#region Form
  const title = staff ? (staff.roles.length === 0 ? 'Give Role' : 'Edit Staff') : 'Add Staff'
  const { control, handleSubmit, reset, setValue } = useForm<StaffFormValues>({ resolver: zodResolver(staffSchema), mode: 'onBlur', defaultValues: toStaffFormValues(staff) })
  const roles = useWatch({ control, name: 'roles' })
  const confidential = useWatch({ control, name: 'confidential' })
  const directoryId = useWatch({ control, name: 'directoryId' })
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset(toStaffFormValues(staff))
      setError(undefined)
    }
  }, [open, staff, reset])

  // Picking a person already in Catholic Connect fills in the name and contact.
  useEffect(() => {
    const person = people.find((item) => String(item.id) === directoryId)
    if (!person) return
    setValue('title', person.title)
    setValue('firstName', person.firstName, { shouldValidate: true })
    setValue('lastName', person.lastName, { shouldValidate: true })
    setValue('email', person.email, { shouldValidate: true })
    setValue('phone', person.phone)
  }, [directoryId, people, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    save.mutate({ id: staff?.id ?? null, input: toStaffInput(values) }, {
      onSuccess: (result) => { notify.result('Staff And Rights', result); onClose() },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgStaff"
      open={open}
      onClose={onClose}
      title={title}
      description={staff ? staff.source : 'An invitation e-mail is sent when you save.'}
      placement="right"
      size="lg"
      footer={(
        <>
          <Button id="btnSaveStaff" type="submit" form="formStaff" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
          <Button id="btnCancelStaff" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Form id="formStaff" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={title}>
        <FormRequiredNote id="txtStaffRequiredNote" placement="inline" />
        <FormSection id="sectionStaffPerson" title="Person" icon={<Icon as={UserRound} />} level="secondary">
          <FormGrid cols={2}>
            <Show when={!staff}>
              <FormSpan>
                <FormSelect control={control} id="ddlExistingPerson" name="directoryId" label="Search Existing Person" placeholder="Select existing person" options={directoryOptions(people)} hint="Someone already in Catholic Connect; or leave it empty and type the name." />
              </FormSpan>
            </Show>
            <FormSelect control={control} id="ddlTitle" name="title" label="Title" placeholder="Select title" options={TITLE_OPTIONS} searchable={false} />
            <FormTextField control={control} id="txtFirstName" name="firstName" label="First Name" placeholder="Enter first name" maxLength={STAFF_FIELD_LIMITS.name} autoFocus required />
            <FormTextField control={control} id="txtLastName" name="lastName" label="Last Name" placeholder="Enter last name" maxLength={STAFF_FIELD_LIMITS.name} required />
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={STAFF_FIELD_LIMITS.email} required />
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionStaffRole" title="Role And Rights" icon={<Icon as={ShieldCheck} />} level="secondary">
          <FormGrid cols={2}>
            <FormCheckboxGroup control={control} id="chkRoles" name="roles" legend="Role" options={ROLE_OPTIONS} required />
            <Show when={roles.includes('Admin')}>
              <FormCheckboxGroup control={control} id="chkPermissionGroups" name="groups" legend="Permission Groups" options={GROUP_OPTIONS} required />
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
