import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useFamilyProfile } from '../hooks/useFamilyProfile'
import type { FamilyProfileMember } from '../types/FamilyProfile.types'
import { familyProfileAddress, familyProfileStatusTone } from '../utils/familyProfileUtils'

const PAGE_TITLE = 'Family Profile'

/**
 * Family Profile (`/family-profile`, menu "My Family", feature 301, phase 16 step B): the signed-in member's own family, read only (nothing can be added,
 * changed or removed here). Another member shows only the name, relationship, Head of Family flag and status; the member's own e-mail, mobile and date of
 * birth are shown in My Details (owner decision F16, applied by the server).
 */
export default function FamilyProfilePage() {
  //#region Hooks
  const profile = useFamilyProfile()
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyProfileMember>[]>(() => [
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'relationshipName', header: 'Relationship', accessorKey: 'relationshipName' },
    { id: 'flags', header: 'Head Of Family', enableSorting: false, cell: ({ row }) => (
      <Stack gap={1}>
        <Show when={row.original.isHead}><Badge tone="gold">Head Of Family</Badge></Show>
        <Show when={row.original.isSelf}><Badge tone="info">You</Badge></Show>
        <Show when={!row.original.isHead && !row.original.isSelf}>-</Show>
      </Stack>
    ) },
    { id: 'status', header: 'Status', enableSorting: false, accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => <Badge tone={familyProfileStatusTone(row.original.isActive)} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge> },
  ], [])
  //#endregion

  //#region Render
  if (profile.isLoading) return <PageSpinner />
  if (profile.error || !profile.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>

  const { family, members } = profile.data
  const self = members.find((member) => member.isSelf)

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Your family as registered by the parish. Contact the parish office to change it." />
      <PrimaryCard id="sectionFamilyInformation" title="Family Information">
        <Grid cols={3} gap={4}>
          <Fact id="txtFamilyName" label="Family Name" value={family.name} />
          <Fact id="txtFamilyReference" label="Family Reference Number" value={family.code} />
          <Fact id="txtFamilyStatus" label="Status" value={<Badge tone={familyProfileStatusTone(family.isActive)} dot>{family.isActive ? 'Active' : 'Inactive'}</Badge>} />
          <Fact id="txtRegisteredParish" label="Registered Parish" value={family.parishName} />
          <Fact id="txtDiocese" label="Diocese" value={family.dioceseName} />
          <Fact id="txtMissionParish" label="Mission Parish" value={family.missionParishName} />
          <Fact id="txtHeadOfFamily" label="Head Of Family" value={family.headName} />
          <Fact id="txtRegisteredOn" label="Registered On" value={formatDate(family.registeredOn)} />
          <Fact id="txtHomePhone" label="Home Phone" value={family.homePhone} />
          <Fact id="txtFamilyEmail" label="Email" value={family.email} />
          <Fact id="txtFamilyAddress" label="Address" value={familyProfileAddress(family)} />
        </Grid>
      </PrimaryCard>
      <Show when={family.householdCode !== null}>
        <PrimaryCard id="sectionHousehold" title="Household">
          <Grid cols={3} gap={4}>
            <Fact id="txtHouseholdName" label="Household Name" value={family.householdName} />
            <Fact id="txtHouseholdReference" label="Household Reference" value={family.householdCode} />
            <Fact id="txtHeadOfHousehold" label="Head Of Household" value={family.householdHeadName} />
          </Grid>
        </PrimaryCard>
      </Show>
      <Show when={self}>
        <PrimaryCard id="sectionMyDetails" title="My Details">
          <Grid cols={3} gap={4}>
            <Fact id="txtMyName" label="Name" value={self?.fullName} />
            <Fact id="txtMyRelationship" label="Relationship" value={self?.relationshipName} />
            <Fact id="txtMyDateOfBirth" label="Date Of Birth" value={formatDate(self?.dateOfBirth)} />
            <Fact id="txtMyEmail" label="Email" value={self?.email} />
            <Fact id="txtMyMobile" label="Mobile Number" value={self?.mobile} />
          </Grid>
        </PrimaryCard>
      </Show>
      <PrimaryCard id="sectionFamilyMembers" title="Family Members">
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
    </Stack>
  )
  //#endregion
}
