import { useMemo, useState } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { Church, House, IdCard, Pencil, Phone, UserPlus, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { DetailList, Grid, PageHeader, PageTitleBar, ProfileHero, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useFamilyProfile, useFamilySacramentStatus, useMyHouseholdSummary } from '../hooks/useFamilyProfile'
import type { FamilyProfileMember, FamilySacramentStatus } from '../types/FamilyProfile.types'
import {
  STATUS_SACRAMENTS, familyProfileAddress, familyProfileMailingAddress, familyProfileStatusTone, memberCountLabel, sacramentStatusLabel,
  sacramentStatusTone, yearsLabel,
} from '../utils/familyProfileUtils'
import { AddFamilyMemberModal } from './partials/AddFamilyMemberModal'
import { EditFamilyInfoModal } from './partials/EditFamilyInfoModal'
import { FamilyMemberAvatar } from './partials/FamilyMemberAvatar'
import { FamilyMemberRequestsCard } from './partials/FamilyMemberRequestsCard'
import { HouseholdCard } from './partials/HouseholdCard'

const PAGE_TITLE = 'Family Profile'

/**
 * Family Profile (`/family-profile`, menu "My Family", feature 301, phase 16 step B and script 885), laid out after the member profile prototype
 * (demo `parish/my-profile.html`, 2026-12-14): a summary card (the head's photo, the family name with its status chips, the family reference number and four
 * key facts), Family Details and Contact Details side by side, My Details and Parish Registration side by side, then the Family Members and the Family
 * Sacramental Status; when the family belongs to a household, the Household card sits above the Family Members (script 906). Another member shows only
 * the photo, name, relationship, Head of Family flag and status; the member's own e-mail, mobile and date of birth are shown in My Details (owner decision
 * F16, applied by the server). When General Settings allows it, the Head of Family updates the family's home phone, e-mail, address and mailing address in
 * the Edit Family Info dialog; otherwise the page is read only and says so. The Head of Family of an active family also asks the parish for a new member
 * with Add Family Member (script 908): the request waits on the parish's New Registrations page and is listed in the Family Member Requests card.
 */
export default function FamilyProfilePage() {
  //#region Hooks
  const profile = useFamilyProfile()
  const status = useFamilySacramentStatus()
  const household = useMyHouseholdSummary()
  //#endregion

  //#region States
  const [editing, setEditing] = useState(false)
  const [addingMember, setAddingMember] = useState(false)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyProfileMember>[]>(() => [
    { id: 'fullName', header: 'Name', accessorKey: 'fullName', cell: ({ row }) => (
      <Row gap={2}>
        <FamilyMemberAvatar memberId={row.original.id} name={row.original.fullName} hasPhoto={row.original.hasPhoto} />
        {row.original.fullName}
      </Row>
    ) },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    { id: 'flags', header: 'Role', enableSorting: false, cell: ({ row }) => (
      <Row gap={1} wrap>
        <Show when={row.original.isHead}><Badge tone="gold">Head Of Family</Badge></Show>
        <Show when={row.original.isSelf}><Badge tone="info">You</Badge></Show>
        <Show when={!row.original.isHead && !row.original.isSelf}>-</Show>
      </Row>
    ) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => <Badge tone={familyProfileStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])

  const statusColumns = useMemo<ColumnDef<FamilySacramentStatus>[]>(() => [
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    ...STATUS_SACRAMENTS.map((sacrament): ColumnDef<FamilySacramentStatus> => ({
      id: sacrament.id,
      header: sacrament.header,
      enableSorting: false,
      accessorFn: (row) => sacramentStatusLabel(sacrament.received(row)),
      cell: ({ row }) => <Badge tone={sacramentStatusTone(sacrament.received(row.original))} dot>{sacramentStatusLabel(sacrament.received(row.original))}</Badge>,
    })),
  ], [])
  //#endregion

  //#region Render
  if (profile.isLoading) return <PageSpinner />
  if (profile.error || !profile.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>

  const { family, members } = profile.data
  const self = members.find((member) => member.isSelf)
  const head = members.find((member) => member.isHead)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Your family as held in the parish register."
        actions={
          <Row gap={2} wrap>
            <Show when={family.isOwnHead && family.isActive}>
              <Button id="btnAddFamilyMember" variant="outline" startIcon={<Icon as={UserPlus} />} onClick={() => { setAddingMember(true) }}>Add Family Member</Button>
            </Show>
            <Show when={family.canEditFamily}>
              <Button id="btnEditFamilyInfo" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit Family Info</Button>
            </Show>
          </Row>
        }
      />
      <PageTitleBar />
      <Alert tone="info" title={family.canEditFamily ? 'Head Of Family' : 'Read Only'}>
        {family.canEditFamily
          ? 'As head of the family you can update the home phone, email and addresses with Edit Family Info. Contact the parish office to change any other detail.'
          : 'This profile is read-only. To correct or change any detail, contact the parish office; they update your family record.'}
      </Alert>
      <ProfileHero
        id="sectionFamilySummary"
        title={family.name}
        avatar={head ? <FamilyMemberAvatar memberId={head.id} name={head.fullName} hasPhoto={head.hasPhoto} size="lg" /> : undefined}
        badges={
          <>
            <Badge tone={familyProfileStatusTone(family.isActive)} dot>{family.isActive ? 'Active Family' : 'Inactive Family'}</Badge>
            <Show when={family.isOwnHead}><Badge tone="gold">You Are The Head Of Family</Badge></Show>
            <Show when={family.householdName !== null}><Badge tone="primary">{family.householdName}</Badge></Show>
          </>
        }
        referenceLabel="Family Reference Number"
        referenceValue={family.code}
        referenceId="txtFamilyReference"
        facts={[
          { label: 'Head Of Family', value: family.headName },
          { label: 'Registered On', value: formatDate(family.registeredOn) },
          { label: 'Registered For', value: yearsLabel(family.registeredOn) },
          { label: 'Family Members', value: memberCountLabel(members.length) },
        ]}
      />
      <Grid cols="pair-lg" gap={6}>
        <PrimaryCard id="sectionFamilyDetails" title={<Row gap={2}><Icon as={House} />Family Details</Row>}>
          <DetailList
            items={[
              { id: 'txtFamilyName', label: 'Family Name', value: family.name },
              { id: 'txtHeadOfFamily', label: 'Head Of Family', value: family.headName },
              { id: 'txtFamilyStatus', label: 'Status', value: <Badge tone={familyProfileStatusTone(family.isActive)} dot>{family.isActive ? 'Active' : 'Inactive'}</Badge> },
              { id: 'txtRegisteredOn', label: 'Registered On', value: formatDate(family.registeredOn), note: yearsLabel(family.registeredOn) },
            ]}
          />
        </PrimaryCard>
        <PrimaryCard id="sectionContactDetails" title={<Row gap={2}><Icon as={Phone} />Contact Details</Row>}>
          <DetailList
            items={[
              { id: 'txtHomePhone', label: 'Home Phone', value: family.homePhone },
              { id: 'txtFamilyEmail', label: 'Email', value: family.email },
              { id: 'txtFamilyAddress', label: 'Address', value: familyProfileAddress(family) },
              { id: 'txtFamilyMailingAddress', label: 'Mailing Address', value: familyProfileMailingAddress(family) },
            ]}
          />
        </PrimaryCard>
        <Show when={self}>
          <PrimaryCard id="sectionMyDetails" title={<Row gap={2}><Icon as={IdCard} />My Details</Row>}>
            <DetailList
              items={[
                { id: 'txtMyName', label: 'Name', value: self?.fullName },
                { id: 'txtMyRelationship', label: 'Relationship', value: self?.relationshipName },
                { id: 'txtMyDateOfBirth', label: 'Date Of Birth', value: formatDate(self?.dateOfBirth), note: yearsLabel(self?.dateOfBirth) },
                { id: 'txtMyEmail', label: 'Email', value: self?.email },
                { id: 'txtMyMobile', label: 'Mobile Number', value: self?.mobile },
              ]}
            />
          </PrimaryCard>
        </Show>
        <PrimaryCard id="sectionParishRegistration" title={<Row gap={2}><Icon as={Church} />Parish Registration</Row>}>
          <DetailList
            items={[
              { id: 'txtRegisteredParish', label: 'Registered Parish', value: family.parishName },
              { id: 'txtDiocese', label: 'Diocese', value: family.dioceseName },
              { id: 'txtMissionParish', label: 'Mission Parish', value: family.missionParishName },
              { id: 'txtFamilyReferenceNumber', label: 'Family Reference Number', value: family.code },
            ]}
          />
        </PrimaryCard>
      </Grid>
      {household.data ? <HouseholdCard household={household.data} /> : null}
      <PrimaryCard id="sectionFamilyMembers" title={<Row gap={2}><Icon as={Users} />Family Members</Row>} actions={<Text tone="muted" size="sm">{memberCountLabel(members.length)}</Text>}>
        <DataTable
          id="tblFamilyProfileMembers"
          embedded
          columns={columns}
          data={members}
          getRowId={(row) => String(row.id)}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Members Found"
          emptyDescription="The parish has not registered members for this family."
        />
      </PrimaryCard>
      <Show when={family.isOwnHead}>
        <FamilyMemberRequestsCard />
      </Show>
      <PrimaryCard id="sectionFamilySacramentalStatus" title="Family Sacramental Status" description="The sacraments recorded by the parishes. Contact the parish office if one is missing.">
        <DataTable
          id="tblFamilySacramentalStatus"
          embedded
          columns={statusColumns}
          data={status.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={status.isLoading || status.isFetching}
          error={status.error ? errorMessage(status.error) : null}
          onRetry={() => { void status.refetch() }}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Members Found"
          emptyDescription="No member's sacraments can be shown yet."
        />
      </PrimaryCard>
      <Show when={family.isOwnHead && family.isActive}>
        <AddFamilyMemberModal open={addingMember} pageTitle={PAGE_TITLE} onClose={() => { setAddingMember(false) }} />
      </Show>
      <Show when={family.canEditFamily}>
        <EditFamilyInfoModal family={family} open={editing} pageTitle={PAGE_TITLE} onClose={() => { setEditing(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
