import { useState } from 'react'
import { Save, UserPlus, X, Users } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan } from '@app/components/form'
import { FormRadioGroup, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateGroup, useGroup, useRelationTypes, useUpdateGroup } from '../hooks/useGroups'
import type { GroupFormValues } from '../types/Group.types'
import { GROUP_PATHS, GROUP_TYPE_OPTIONS, emptyGroup, groupIdFromState, groupTypeLabel, toCreateInput, toFormValues, toUpdateInput } from '../utils/groupUtils'
import { GROUP_FIELD_LIMITS, groupSchema } from '../validators/Group.validator'
import { GroupInviteModal } from './partials/GroupInviteModal'
import { GroupMembersEditor } from './partials/GroupMembersEditor'
import { PendingInvitationsTable } from './partials/PendingInvitationsTable'

/**
 * Add (`/groups/add`) and edit (`/groups/edit`, the id in `location.state`) a group (legacy `group-add`). An add chooses the type (Family Group,
 * the default, or Friends Group; it never changes afterwards) and opens the edit page of the new group, where a group admin saves the members
 * (admin flag, relation type of a family group), removes members, invites e-mails (an e-mail without an account waits as a pending
 * invitation until it signs up; no mail is sent while mail is off) and deletes pending invitations.
 */
export default function GroupFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === GROUP_PATHS.edit
  const id = isEdit ? groupIdFromState(routeState) : undefined
  const access = useFeatureAccess(GROUP_PATHS.list)
  const existing = useGroup(id)
  const relationTypes = useRelationTypes()
  const create = useCreateGroup()
  const update = useUpdateGroup()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit Group' : 'Add Group'
  const [formError, setFormError] = useState<string>()
  const [inviteOpen, setInviteOpen] = useState(false)
  const [alreadyMembers, setAlreadyMembers] = useState<string[]>([])
  const group = existing.data
  const canManage = access.canWrite && group?.isGroupAdmin === true
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<GroupFormValues>({
    resolver: zodResolver(groupSchema),
    defaultValues: emptyGroup(),
    values: group ? toFormValues(group) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: GroupFormValues) => {
    setFormError(undefined)
    try {
      if (isEdit) {
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(id ?? 0, values)))
        void navigate(GROUP_PATHS.list)
      } else {
        const created = await create.mutateAsync(toCreateInput(values))
        notify.result(pageTitle, created)
        void navigate(GROUP_PATHS.edit, { state: { id: created.data.groupId }, replace: true })
      }
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<GroupFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(GROUP_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={GROUP_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || relationTypes.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formGroup" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionGroupDetails" icon={<Icon as={Users} />} title="Group Details">
          <Show when={!isEdit} fallback={<Fact id="txtGroupType" label="Group Type" value={group ? groupTypeLabel(group.isFamilyGroup) : ''} />}>
            <FormRadioGroup id="rdoGroupType" control={control} name="groupType" legend="Group Type" required inline options={[...GROUP_TYPE_OPTIONS]} />
          </Show>
          <FormGrid>
            <FormTextField id="txtGroupName" control={control} name="groupName" label="Group Name" required autoFocus placeholder="Enter group name" maxLength={GROUP_FIELD_LIMITS.groupName} />
            <FormSpan>
              <FormTextarea id="txtaPurpose" control={control} name="purpose" label="Purpose" required placeholder="Enter purpose" maxLength={GROUP_FIELD_LIMITS.purpose} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions variant={isEdit ? 'inline' : 'bar'}>
          <Button id="btnSaveGroup" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting} disabled={isEdit && !canManage}>Save</Button>
          <Button id="btnCancelGroup" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>

      <Show when={isEdit && group}>
        <PrimaryCard
          title="Group Members"
          actions={canManage ? <Button id="btnInviteMembers" variant="outline" startIcon={<Icon as={UserPlus} />} onClick={() => { setInviteOpen(true) }}>Invite Members</Button> : undefined}
        >
          <Stack gap={4}>
            <Show when={alreadyMembers.length > 0}>
              <Fact id="txtAlreadyMembers" label="Group Member Exists Already" value={alreadyMembers.join(', ')} />
            </Show>
            {group && <GroupMembersEditor group={group} relationTypes={relationTypes.data ?? []} canManage={canManage} pageTitle={pageTitle} />}
          </Stack>
        </PrimaryCard>
        <Show when={canManage}>
          <PrimaryCard title="Pending Invitations" description="Email addresses without an account; they join the invitation when they sign up.">
            {group && <PendingInvitationsTable groupId={group.groupId} pageTitle={pageTitle} />}
          </PrimaryCard>
        </Show>
      </Show>
      {group && (
        <GroupInviteModal groupId={group.groupId} open={inviteOpen} pageTitle={pageTitle} onClose={() => { setInviteOpen(false) }} onInvited={setAlreadyMembers} />
      )}
    </Stack>
  )
  //#endregion
}
