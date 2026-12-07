import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useTransferHistory } from '../../hooks/useMembers'
import type { MemberTabProps, MemberTransfer } from '../../types/Member.types'
import { MEMBER_KIND_OPTIONS, MEMBER_STATUS_OPTIONS, memberAddress, memberName, memberStatusTone, statusText } from '../../utils/memberUtils'

const PAGE_TITLE = 'Member Details'

/**
 * The Details tab of Member Details: the person (name, kind, date of birth, contacts, address), the membership (diocese, house and role of the current residence,
 * entry and profession dates, status) and the Transfer History between dioceses (RC18). Read only; Edit and Transfer are the page's buttons.
 */
export function MemberDetailsTab({ member }: MemberTabProps) {
  //#region Hooks
  const transfers = useTransferHistory(member.id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MemberTransfer>[]>(() => [
    { id: 'transferDate', header: 'Transfer Date', accessorFn: (row) => formatDate(row.transferDate), enableSorting: false },
    { id: 'fromDiocese', header: 'From Diocese', accessorKey: 'fromDioceseName', enableSorting: false },
    { id: 'toDiocese', header: 'To Diocese', accessorKey: 'toDioceseName', enableSorting: false },
    { id: 'transferredBy', header: 'Transferred By', accessorFn: (row) => row.transferredByName ?? '-', enableSorting: false },
    { id: 'notes', header: 'Notes', accessorFn: (row) => row.notes ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <SecondaryCard id="cardMemberPerson" title="Person">
        <Grid cols={3}>
          <Fact id="txtMemberName" label="Name" value={memberName(member)} />
          <Fact id="txtMemberKind" label="Kind" value={statusText(MEMBER_KIND_OPTIONS, member.memberKind)} />
          <Fact id="txtMemberDateOfBirth" label="Date Of Birth" value={formatDate(member.dateOfBirth)} />
          <Fact id="txtMemberEmail" label="Email" value={member.email} />
          <Fact id="txtMemberMobile" label="Mobile Number" value={member.mobile} />
          <Fact id="txtMemberAddress" label="Address" value={memberAddress(member)} />
        </Grid>
      </SecondaryCard>
      <SecondaryCard id="cardMemberMembership" title="Membership">
        <Grid cols={3}>
          <Fact id="txtMemberCongregation" label="Congregation" value={member.congregationName} />
          <Fact id="txtMemberDiocese" label="Diocese" value={member.dioceseName} />
          <Fact id="txtMemberHouse" label="House" value={member.houseName} />
          <Fact id="txtMemberHouseRole" label="House Role" value={member.houseRoleName} />
          <Fact id="txtMemberStatus" label="Status" value={<Badge tone={memberStatusTone(member.memberStatus)} dot>{statusText(MEMBER_STATUS_OPTIONS, member.memberStatus)}</Badge>} />
          <Fact id="txtMemberStatusDate" label="Status Date" value={formatDate(member.statusDate)} />
          <Fact id="txtMemberEntryDate" label="Entry Date" value={formatDate(member.entryDate)} />
          <Fact id="txtMemberFirstProfessionDate" label="First Profession Date" value={formatDate(member.firstProfessionDate)} />
          <Fact id="txtMemberPerpetualProfessionDate" label="Perpetual Profession Date" value={formatDate(member.perpetualProfessionDate)} />
        </Grid>
        <Fact id="txtMemberNotes" label="Notes" value={member.notes} multiline />
      </SecondaryCard>
      <Show when={transfers.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(transfers.error)}</Alert>
      </Show>
      <SecondaryCard id="cardMemberTransfers" title="Transfer History">
        <DataTable
          level="tertiary"
          id="tblMemberTransfers"
          columns={columns}
          data={transfers.data ?? []}
          getRowId={(row) => String(row.id)}
          loading={transfers.isLoading || transfers.isFetching}
          searchable={false}
          columnMenu={false}
          emptyTitle="No Transfers Recorded"
          emptyDescription="A transfer to another diocese of the congregation is listed here."
        />
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
