import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Pencil, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useRemoveMemberPhoto, useUploadMemberPhoto } from '../../hooks/useProfile'
import type { MemberProfile, MemberProfileFamilyMember } from '../../types/Profile.types'
import { memberFullName, memberGenderName, memberMaritalStatusName, memberStatusTone } from '../../utils/profileUtils'
import { PROFILE_FILE_LIMITS } from '../../validators/Profile.validator'
import { EditMemberContactModal } from './EditMemberContactModal'
import { MemberPhotoAvatar } from './MemberPhotoAvatar'

interface MemberProfileViewProps {
  member: MemberProfile
  members: MemberProfileFamilyMember[]
  /** The sign-in e-mail of the account (it never changes here). */
  signInEmail: string
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The member view of My Profile (Member role, script 860): the photo, the personal details kept by the parish office, the contact, the family, household
 * and parish, and the family's members with their photos. When General Settings allows it the member uploads or removes their own photo (never required)
 * and edits their mobile number and e-mail; otherwise the view is read only.
 */
export function MemberProfileView({ member, members, signInEmail, pageTitle }: MemberProfileViewProps) {
  //#region Hooks
  const upload = useUploadMemberPhoto()
  const remove = useRemoveMemberPhoto(member.id)
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [editing, setEditing] = useState(false)
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Functions
  const name = memberFullName(member)
  //#endregion

  //#region Handlers
  const uploadPhoto = () => {
    const file = files[0]
    if (!file) return
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removePhoto = () => {
    remove.mutate(undefined, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberProfileFamilyMember>[]>(() => [
    { id: 'fullName', header: 'Name', accessorKey: 'fullName', cell: ({ row }) => (
      <Row gap={2}>
        <MemberPhotoAvatar memberId={row.original.id} name={row.original.fullName} hasPhoto={row.original.hasPhoto} />
        {row.original.fullName}
      </Row>
    ) },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    { id: 'flags', header: 'Head Of Family', enableSorting: false, cell: ({ row }) => (
      <Stack gap={1}>
        <Show when={row.original.isHead}><Badge tone="gold">Head Of Family</Badge></Show>
        <Show when={row.original.isSelf}><Badge tone="info">You</Badge></Show>
        <Show when={!row.original.isHead && !row.original.isSelf}>-</Show>
      </Stack>
    ) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => <Badge tone={memberStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  //#endregion

  //#region Render
  return (
    <>
      <SecondaryCard id="sectionMemberInformation" title="Member Information" description={member.canEditContact ? undefined : 'Kept by the parish office. Contact the parish office to change it.'}>
        <Stack gap={4}>
          <Row gap={4} wrap>
            <MemberPhotoAvatar memberId={member.id} name={name} hasPhoto={member.hasPhoto} size="lg" />
            <Stack gap={1}>
              <Text id="txtMemberName" size="md" weight="semibold">{name}</Text>
              <Text id="txtMemberCode" tone="muted">{member.code}</Text>
              <Text id="txtMemberSignInEmail" tone="muted">{signInEmail}</Text>
            </Stack>
          </Row>
          <Show when={member.canEditContact}>
            <FileDropzone id="fileMemberPhoto" label="Upload Photo" value={files} onChange={setFiles} extensions={PROFILE_FILE_LIMITS.extensions} maxSizeMb={PROFILE_FILE_LIMITS.maxSizeMb} onReject={(message) => { notify.warning(pageTitle, message) }} />
            <Row gap={2} wrap>
              <Show when={files.length > 0}>
                <Button id="btnUploadMemberPhoto" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={uploadPhoto}>Upload Photo</Button>
              </Show>
              <Show when={member.hasPhoto}>
                <Button id="btnRemoveMemberPhoto" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirmRemove(true) }}>Remove Photo</Button>
              </Show>
            </Row>
          </Show>
          <Grid cols={3} gap={4}>
            <Fact id="txtMemberDateOfBirth" label="Date Of Birth" value={formatDate(member.dateOfBirth)} />
            <Fact id="txtMemberGender" label="Gender" value={memberGenderName(member.gender)} />
            <Fact id="txtMemberMaritalStatus" label="Marital Status" value={memberMaritalStatusName(member.maritalStatus)} />
            <Fact id="txtMemberBloodGroup" label="Blood Group" value={member.bloodGroupName} />
            <Fact id="txtMemberEthnicity" label="Ethnicity" value={member.ethnicityName} />
            <Fact id="txtMemberRelationship" label="Relationship" value={member.relationshipName} />
            <Fact id="txtMemberSince" label="Member Since" value={formatDate(member.memberSince)} />
            <Fact id="txtMemberStatus" label="Status" value={<Badge tone={memberStatusTone(member.isActive)} dot>{member.isActive ? 'Active' : 'Inactive'}</Badge>} />
          </Grid>
        </Stack>
      </SecondaryCard>
      <SecondaryCard
        id="sectionMemberContact"
        title="Contact Details"
        actions={member.canEditContact ? <Button id="btnEditMemberContact" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit Contact</Button> : undefined}
      >
        <Grid cols={2} gap={4}>
          <Fact id="txtMemberMobile" label="Mobile Number" value={member.mobile} />
          <Fact id="txtMemberEmail" label="Email" value={member.email} />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="sectionMemberFamily" title="Family And Parish">
        <Grid cols={3} gap={4}>
          <Fact id="txtMemberFamilyName" label="Family Name" value={member.familyName} />
          <Fact id="txtMemberFamilyCode" label="Family Reference Number" value={member.familyCode} />
          <Fact id="txtMemberIsHead" label="Head Of Family" value={member.isHead ? 'Yes' : 'No'} />
          <Fact id="txtMemberFamilyRegisteredOn" label="Family Registered On" value={formatDate(member.familyRegisteredOn)} />
          <Fact id="txtMemberParish" label="Parish" value={member.parishName} />
          <Fact id="txtMemberMissionParish" label="Mission Parish" value={member.missionParishName} />
          <Fact id="txtMemberHousehold" label="Household" value={member.householdName === null ? null : `${member.householdName} (${member.householdCode ?? '-'})`} />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="sectionMemberFamilyMembers" title="Family Members">
        <DataTable
          id="tblMemberFamilyMembers"
          embedded
          columns={columns}
          data={members}
          getRowId={(row) => String(row.id)}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Members Found"
          emptyDescription="The parish has not registered members for this family."
        />
      </SecondaryCard>
      <Show when={member.canEditContact}>
        <EditMemberContactModal member={member} open={editing} pageTitle={pageTitle} onClose={() => { setEditing(false) }} />
      </Show>
      <ConfirmDialog
        id="dlgRemoveMemberPhoto"
        open={confirmRemove}
        title="Remove Photo"
        message="Are you sure to remove your Photo? This cannot be undone."
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removePhoto}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </>
  )
  //#endregion
}
