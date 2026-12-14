import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useFamilyTransferDetails } from '../../hooks/useFamilyTransfers'
import type { FamilyTransferAction, FamilyTransferMember, FamilyTransferRow } from '../../types/FamilyTransfer.types'
import { familyTransferActionLabel, familyTransferStatusTone } from '../../utils/familyTransferUtils'

export interface FamilyTransferDetailsDialogProps {
  /** The request whose details are shown; null keeps the dialog closed. */
  item: FamilyTransferRow | null
  pageTitle: string
  onClose: () => void
}

/** "Transfer Request Details": the request with both decisions, the members of the family it moves and every action on it, latest first. */
export function FamilyTransferDetailsDialog({ item, pageTitle, onClose }: FamilyTransferDetailsDialogProps) {
  //#region Hooks
  const details = useFamilyTransferDetails(item?.id)
  const request = details.data?.request
  //#endregion

  //#region Columns
  const memberColumns = useMemo<ColumnDef<FamilyTransferMember>[]>(() => [
    { id: 'code', header: 'Member Ref', accessorKey: 'code' },
    { id: 'fullName', header: 'Name', accessorKey: 'fullName' },
    { id: 'relationshipName', header: 'Relationship', accessorFn: (row) => (row.isHead ? 'Head Of Family' : row.relationshipName) },
    { id: 'state', header: 'Moves', accessorFn: (row) => (row.isActive && !row.isArchived ? 'Yes' : 'No (Inactive Or Archived)') },
  ], [])

  const historyColumns = useMemo<ColumnDef<FamilyTransferAction>[]>(() => [
    { id: 'at', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.at) },
    { id: 'action', header: 'Action', accessorFn: (row) => familyTransferActionLabel(row.action) },
    { id: 'byName', header: 'By', accessorFn: (row) => row.byName ?? '-' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFamilyTransferDetails" open={item !== null} onClose={onClose} title="Transfer Request Details" description={item ? `${item.code} · ${item.familyName}` : undefined} size="xl">
      <Show when={details.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={details.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
      </Show>
      {request !== undefined && (
        <Stack gap={4}>
          <Grid cols={3} gap={4}>
            <Fact id="txtTransferReference" label="Request Ref" value={request.code} />
            <Fact id="txtTransferFamily" label="Family" value={`${request.familyName} (${request.familyCode})`} />
            <Fact id="txtTransferHead" label="Head Of Family" value={request.headName} />
            <Fact id="txtTransferFrom" label="From Parish" value={`${request.fromParishName} (${request.fromDioceseName})`} />
            <Fact id="txtTransferTo" label="To Parish" value={`${request.toParishName} (${request.toDioceseName})`} />
            <Fact id="txtTransferStatus" label="Status" value={<Badge tone={familyTransferStatusTone(request.status)} dot>{request.statusName}</Badge>} />
            <Fact id="txtTransferRequestedBy" label="Requested By" value={request.requestedByName} />
            <Fact id="txtTransferRequestedAt" label="Requested On" value={formatUtcDateTime(request.requestedAt)} />
            <Fact id="txtTransferProposedOn" label="Proposed Transfer Date" value={formatDate(request.proposedOn)} />
            <Fact id="txtTransferReason" label="Transfer Reason" value={request.reason} multiline />
            <Fact id="txtTransferRemarks" label="Remarks" value={request.remarks} multiline />
            <Fact id="txtTransferEffectiveOn" label="Transferred On" value={formatDate(request.effectiveOn)} />
            <Fact id="txtTransferSourceDecision" label="Source Parish Decision" value={request.sourceDecidedAt ? `${request.sourceDecidedByName ?? '-'} · ${formatUtcDateTime(request.sourceDecidedAt)}` : null} />
            <Fact id="txtTransferSourceNote" label="Source Parish Note" value={request.sourceNote} multiline />
            <Fact id="txtTransferDestinationDecision" label="Destination Parish Decision" value={request.destinationDecidedAt ? `${request.destinationDecidedByName ?? '-'} · ${formatUtcDateTime(request.destinationDecidedAt)}` : null} />
            <Fact id="txtTransferDestinationNote" label="Destination Parish Note" value={request.destinationNote} multiline />
          </Grid>
          <SecondaryCard title="Members">
            <DataTable id="tblFamilyTransferMembers" embedded columns={memberColumns} data={details.data?.members ?? []} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false}
              emptyTitle="No Members" emptyDescription="The family has no members." />
          </SecondaryCard>
          <SecondaryCard title="History">
            <DataTable id="tblFamilyTransferHistory" embedded columns={historyColumns} data={details.data?.history ?? []} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false}
              emptyTitle="No History" emptyDescription="No action has been recorded for this request." />
          </SecondaryCard>
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
