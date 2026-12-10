import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useFamilyFormationDetails } from '../../hooks/useFamilyFormations'
import type { FamilyFormationAction, FamilyFormationMember, FamilyFormationRow } from '../../types/FamilyFormation.types'
import { familyFormationActionLabel, familyFormationStatusTone } from '../../utils/familyFormationUtils'

export interface FamilyFormationDetailsDialogProps {
  /** The request whose details are shown; null keeps the dialog closed. */
  item: FamilyFormationRow | null
  pageTitle: string
  onClose: () => void
}

/** "Family Formation Details": the request with both decisions, its two members (previous family and parish, new relationship) and every action, latest first. */
export function FamilyFormationDetailsDialog({ item, pageTitle, onClose }: FamilyFormationDetailsDialogProps) {
  //#region Hooks
  const details = useFamilyFormationDetails(item?.id)
  const request = details.data?.request
  //#endregion

  //#region Columns
  const memberColumns = useMemo<ColumnDef<FamilyFormationMember>[]>(() => [
    { id: 'code', header: 'Member Ref', accessorKey: 'code' },
    { id: 'fullName', header: 'Name', accessorFn: (row) => (row.memberId === request?.headMemberId ? `${row.fullName} (Head Of Family)` : row.fullName) },
    { id: 'relationshipName', header: 'New Relationship', accessorKey: 'relationshipName' },
    { id: 'previousFamilyName', header: 'Previous Family', accessorFn: (row) => `${row.previousFamilyName} (${row.previousFamilyCode})` },
    { id: 'previousParishName', header: 'Previous Parish', accessorKey: 'previousParishName' },
    { id: 'isHeadOfPreviousFamily', header: 'Heads Previous Family', accessorFn: (row) => (row.isHeadOfPreviousFamily ? 'Yes' : 'No') },
  ], [request?.headMemberId])

  const historyColumns = useMemo<ColumnDef<FamilyFormationAction>[]>(() => [
    { id: 'at', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.at) },
    { id: 'action', header: 'Action', accessorFn: (row) => familyFormationActionLabel(row.action) },
    { id: 'byName', header: 'By', accessorFn: (row) => row.byName ?? '-' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgFamilyFormationDetails" open={item !== null} onClose={onClose} title="Family Formation Details" description={item ? `${item.code} · ${item.familyName}` : undefined} size="xl">
      <Show when={details.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={details.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(details.error)}</Alert>
      </Show>
      {request !== undefined && (
        <Stack gap={4}>
          <Grid cols={3} gap={4}>
            <Fact id="txtFormationReference" label="Formation Ref" value={request.code} />
            <Fact id="txtFormationFamilyName" label="New Family" value={request.newFamilyCode ? `${request.familyName} (${request.newFamilyCode})` : request.familyName} />
            <Fact id="txtFormationStatus" label="Status" value={<Badge tone={familyFormationStatusTone(request.status)} dot>{request.statusName}</Badge>} />
            <Fact id="txtFormationDestination" label="Parish Of The New Family" value={`${request.destinationParishName} (${request.destinationDioceseName})`} />
            <Fact id="txtFormationRequestingParish" label="Requested By Parish" value={request.requestingParishName} />
            <Fact id="txtFormationPartnerParish" label="Partner Parish" value={request.partnerParishName} />
            <Fact id="txtFormationRequestedBy" label="Requested By" value={request.requestedByName} />
            <Fact id="txtFormationRequestedAt" label="Requested On" value={formatUtcDateTime(request.requestedAt)} />
            <Fact id="txtFormationEffectiveOn" label="Effective Date" value={formatDate(request.effectiveOn)} />
            <Fact id="txtFormationProposedOn" label="Proposed Effective Date" value={formatDate(request.proposedOn)} />
            <Fact id="txtFormationPhone" label="Home Phone" value={request.homePhone} />
            <Fact id="txtFormationEmail" label="Email" value={request.email} />
            <Fact id="txtFormationAddress" label="Address" value={joinFilled([request.addressLine1, request.addressLine2, request.city, request.stateName, request.zipCode, request.countryName])} multiline />
            <Fact id="txtFormationRemarks" label="Reason Or Remarks" value={request.remarks} multiline />
            <Fact id="txtFormationPartnerDecision" label="Partner Parish Decision" value={request.partnerDecidedAt ? `${request.partnerDecidedByName ?? '-'} · ${formatUtcDateTime(request.partnerDecidedAt)}` : null} />
            <Fact id="txtFormationPartnerNote" label="Partner Parish Note" value={request.partnerNote} multiline />
            <Fact id="txtFormationDestinationDecision" label="Destination Parish Decision" value={request.destinationDecidedAt ? `${request.destinationDecidedByName ?? '-'} · ${formatUtcDateTime(request.destinationDecidedAt)}` : null} />
            <Fact id="txtFormationDestinationNote" label="Destination Parish Note" value={request.destinationNote} multiline />
          </Grid>
          <SecondaryCard title="Members">
            <DataTable id="tblFamilyFormationMembers" embedded columns={memberColumns} data={details.data?.members ?? []} getRowId={(row) => String(row.memberId)} searchable={false} columnMenu={false}
              emptyTitle="No Members" emptyDescription="The request has no members." />
          </SecondaryCard>
          <SecondaryCard title="History">
            <DataTable id="tblFamilyFormationActions" embedded columns={historyColumns} data={details.data?.history ?? []} getRowId={(row) => String(row.id)} searchable={false} columnMenu={false}
              emptyTitle="No History" emptyDescription="No action has been recorded for this request." />
          </SecondaryCard>
        </Stack>
      )}
    </Modal>
  )
  //#endregion
}
