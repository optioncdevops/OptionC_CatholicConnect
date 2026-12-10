import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useMyFamilyTransferDetails } from '../../hooks/useMyFamilyTransfers'
import type { MyFamilyTransferAction, MyFamilyTransferMember, MyFamilyTransferRow } from '../../types/MyFamilyTransfer.types'
import { myFamilyTransferActionLabel, myFamilyTransferStatusTone } from '../../utils/myFamilyTransferUtils'

export interface MyFamilyTransferDetailsDialogProps {
  /** The request whose details are shown; null keeps the dialog closed. */
  item: MyFamilyTransferRow | null
  pageTitle: string
  onClose: () => void
}

/** "Transfer Request Details": the request with the parishes' decisions, the members it moves and every action on it, latest first. */
export function MyFamilyTransferDetailsDialog({ item, pageTitle, onClose }: MyFamilyTransferDetailsDialogProps) {
  //#region Hooks
  const details = useMyFamilyTransferDetails(item?.id)
  const request = details.data?.request
  //#endregion

  //#region Columns
  const memberColumns = useMemo<ColumnDef<MyFamilyTransferMember>[]>(() => [
    { id: 'code', header: 'Member Ref', accessorKey: 'code' },
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'relationshipName', header: 'Relationship', accessorFn: (row) => (row.isHead ? 'Head Of Family' : row.relationshipName) },
  ], [])

  const historyColumns = useMemo<ColumnDef<MyFamilyTransferAction>[]>(() => [
    { id: 'at', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.at) },
    { id: 'action', header: 'Action', accessorFn: (row) => myFamilyTransferActionLabel(row.action) },
    { id: 'byName', header: 'By', accessorFn: (row) => row.byName ?? '-' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgMyFamilyTransferDetails" open={item !== null} onClose={onClose} title="Transfer Request Details" description={item?.code} size="xl">
      <Show when={details.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={details.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
      </Show>
      {request !== undefined && (
        <Stack gap={4}>
          <Grid cols={3} gap={4}>
            <Fact id="txtMyTransferReference" label="Request Ref" value={request.code} />
            <Fact id="txtMyTransferFrom" label="From Parish" value={`${request.fromParishName} (${request.fromDioceseName})`} />
            <Fact id="txtMyTransferTo" label="To Parish" value={`${request.toParishName} (${request.toDioceseName})`} />
            <Fact id="txtMyTransferStatus" label="Status" value={<Badge tone={myFamilyTransferStatusTone(request.status)} dot>{request.statusName}</Badge>} />
            <Fact id="txtMyTransferRequestedBy" label="Requested By" value={request.requestedByName} />
            <Fact id="txtMyTransferRequestedAt" label="Requested On" value={formatUtcDateTime(request.requestedAt)} />
            <Fact id="txtMyTransferProposedOn" label="Proposed Transfer Date" value={formatDate(request.proposedOn)} />
            <Fact id="txtMyTransferEffectiveOn" label="Transferred On" value={formatDate(request.effectiveOn)} />
            <Fact id="txtMyTransferReason" label="Transfer Reason" value={request.reason} multiline />
            <Fact id="txtMyTransferRemarks" label="Remarks" value={request.remarks} multiline />
            <Fact id="txtMyTransferSourceNote" label="Note From Your Parish" value={request.sourceNote} multiline />
            <Fact id="txtMyTransferDestinationNote" label="Note From The Destination Parish" value={request.destinationNote} multiline />
          </Grid>
          <SecondaryCard title="Members">
            <DataTable id="tblMyFamilyTransferMembers" embedded columns={memberColumns} data={details.data?.members ?? []} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false}
              emptyTitle="No Members" emptyDescription="The family has no members." />
          </SecondaryCard>
          <SecondaryCard title="History">
            <DataTable id="tblMyFamilyTransferHistory" embedded columns={historyColumns} data={details.data?.history ?? []} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false}
              emptyTitle="No History" emptyDescription="No action has been recorded for this request." />
          </SecondaryCard>
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
