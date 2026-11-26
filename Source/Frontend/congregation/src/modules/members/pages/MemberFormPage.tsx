import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormAddressLines, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useMember, useMemberPresences, useSaveMember } from '../hooks/useMembers'
import type { MemberDetail, MemberFormValues } from '../types/Member.types'
import { MEMBER_PATHS, MEMBER_STATUS_OPTIONS, emptyMember, memberIdFromState, memberKindOptions, toMemberFields, toMemberFormValues, toPresenceOptions } from '../utils/memberUtils'
import { MEMBER_FIELD_LIMITS, memberSchema } from '../validators/Member.validator'

interface MemberFormProps {
  existing?: MemberDetail
}

/** The form, once the edited member (if any) is read. */
function MemberForm({ existing }: MemberFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.members)
  const role = usePortalRole()
  const presences = useMemberPresences()
  const save = useSaveMember(existing?.id)
  //#endregion

  //#region States
  const isNew = existing === undefined
  const pageTitle = isNew ? 'Add Member' : 'Edit Member'
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<MemberFormValues>({
    resolver: zodResolver(memberSchema(isNew)),
    defaultValues: existing ? toMemberFormValues(existing) : emptyMember(role.congregationType),
  })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const kindOptions = memberKindOptions(role.congregationType)
  //#endregion

  //#region Handlers
  const handleValid = async (values: MemberFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ presenceId: toPositiveInt(values.presenceId) ?? 0, fields: toMemberFields(values) }))
      void navigate(existing ? MEMBER_PATHS.details : MEMBER_PATHS.list, existing ? { state: { id: existing.id } } : undefined)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MemberFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(existing ? MEMBER_PATHS.details : MEMBER_PATHS.list, existing ? { state: { id: existing.id } } : undefined) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formMember" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionPerson" title="Person">
          <FormGrid cols={3}>
            {isNew ? (
              <FormSelect id="ddlMemberDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences.data ?? [])} loading={presences.isFetching} />
            ) : (
              <InputField id="txtMemberDiocese" label="Diocese" value={existing.dioceseName} readOnly disabled />
            )}
            <FormSelect id="ddlMemberKind" control={control} name="memberKind" label="Kind" required placeholder="Select kind" searchable={false} options={kindOptions} disabled={kindOptions.length === 1} />
            <FormTextField id="txtMemberFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={MEMBER_FIELD_LIMITS.name} />
            <FormTextField id="txtMemberLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={MEMBER_FIELD_LIMITS.name} />
            <FormTextField id="dtpMemberDateOfBirth" control={control} name="dateOfBirth" label="Date Of Birth" type="date" required placeholder="Select date of birth" max={today} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionContactDetails" title="Contact Details">
          <FormGrid cols={3}>
            <FormTextField id="txtMemberEmail" control={control} name="email" label="Email" required type="email" placeholder="Enter email" maxLength={MEMBER_FIELD_LIMITS.email} />
            <FormTextField id="txtMemberMobileNumber" control={control} name="mobile" label="Mobile Number" type="tel" placeholder="Enter mobile number" maxLength={MEMBER_FIELD_LIMITS.phone} />
          </FormGrid>
          <FormGrid>
            <FormAddressLines control={control} id="txtaMemberAddress" name1="addressLine1" name2="addressLine2" label="Address" maxLength={MEMBER_FIELD_LIMITS.address} />
            <FormTextField id="txtMemberCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={MEMBER_FIELD_LIMITS.city} />
            <FormTextField id="txtMemberZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={MEMBER_FIELD_LIMITS.zip} />
          </FormGrid>
        </FormSection>

        <FormSection id="sectionMembership" title="Membership">
          <FormGrid cols={3}>
            <FormTextField id="dtpMemberEntryDate" control={control} name="entryDate" label="Entry Date" type="date" placeholder="Select entry date" max={today} />
            <FormTextField id="dtpMemberFirstProfessionDate" control={control} name="firstProfessionDate" label="First Profession Date" type="date" placeholder="Select first profession date" max={today} />
            <FormTextField id="dtpMemberPerpetualProfessionDate" control={control} name="perpetualProfessionDate" label="Perpetual Profession Date" type="date" placeholder="Select perpetual profession date" max={today} />
            <FormSelect id="ddlMemberStatus" control={control} name="memberStatus" label="Status" required placeholder="Select status" searchable={false} options={[...MEMBER_STATUS_OPTIONS]} />
            <FormTextField id="dtpMemberStatusDate" control={control} name="statusDate" label="Status Date" type="date" placeholder="Select status date" max={today} />
          </FormGrid>
          <FormTextarea id="txtaMemberNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={MEMBER_FIELD_LIMITS.notes} showCount />
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveMember" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelMember" variant="outline" onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Add Member (`/add-member`, Provincial only) and Edit Member (`/edit-member`, the member id in `location.state`): the diocese (a new member only; a member moves
 * by Transfer), the kind, the person (name, date of birth, contacts, address; `SaveMember` creates the religious person in the presence's diocese, RC18) and the
 * membership (entry and profession dates, status, notes).
 */
export default function MemberFormPage() {
  const { pathname, state } = useLocation()
  const role = usePortalRole()
  const isEdit = pathname === MEMBER_PATHS.edit
  const id = memberIdFromState(state)
  const existing = useMember(isEdit ? id : undefined)
  if (isEdit && id === undefined) return <Navigate to={MEMBER_PATHS.list} replace />
  if (!isEdit && !role.isProvincial) return <Navigate to={MEMBER_PATHS.list} replace />
  if (role.isLoading) return <PageSpinner />
  if (!isEdit) return <MemberForm />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Member">{errorMessage(existing.error)}</Alert>
  return <MemberForm key={existing.data.id} existing={existing.data} />
}
