import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Check, Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon, Modal, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useApproveProposal, useProposals, useRejectProposal } from '../../hooks/useFormation'
import type { ProposalRow, ReasonValues } from '../../types/Formation.types'
import { stageTone, toProposalQuery } from '../../utils/formationUtils'
import { FORMATION_FIELD_LIMITS, rejectSchema } from '../../validators/Formation.validator'

const TITLE = 'Formation'

/**
 * The stage proposals waiting for approval (paged on the server): the Admin with Formation Decisions approves (the stage changes) or rejects with a
 * reason; anyone else reads them. Hidden when there is none and the caller cannot decide.
 */
export function ProposalsCard({ canDecide }: { canDecide: boolean }) {
  //#region Hooks
  const approve = useApproveProposal()
  const reject = useRejectProposal()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toApprove, setToApprove] = useState<ProposalRow | null>(null)
  const [toReject, setToReject] = useState<ProposalRow | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useProposals(toProposalQuery(state))
  //#endregion

  //#region Form
  const { control, handleSubmit, reset } = useForm<ReasonValues>({ resolver: zodResolver(rejectSchema), mode: 'onBlur', defaultValues: { reason: '' } })
  //#endregion

  //#region Effects
  useEffect(() => { if (toReject) reset({ reason: '' }) }, [toReject, reset])
  //#endregion

  //#region Handlers
  const handleApprove = () => {
    if (!toApprove) return
    approve.mutate(toApprove.id, {
      onSuccess: (result) => { notify.result(TITLE, result); setToApprove(null) },
      onError: (e) => { notify.failure(TITLE, e); setToApprove(null) },
    })
  }
  const submitReject = handleSubmit((values) => {
    if (!toReject) return
    reject.mutate({ id: toReject.id, reason: values.reason.trim() }, {
      onSuccess: (result) => { notify.result(TITLE, result); setToReject(null) },
      onError: (e) => { notify.failure(TITLE, e) },
    })
  }, (errors) => { notify.error('Reject Proposal', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Columns
  const columns: ColumnDef<ProposalRow>[] = [
    {
      id: 'seminarian', header: 'Seminarian', accessorKey: 'seminarianName',
      cell: ({ row }) => <Stack gap={0}><Text weight="semibold">{row.original.seminarianName}</Text><Text size="xs" tone="muted">{row.original.sponsorName ?? ''}</Text></Stack>,
    },
    {
      id: 'move',
      header: 'From → To',
      enableSorting: false,
      accessorFn: (proposal) => `${proposal.fromStageName ?? '-'} → ${proposal.toStageName}`,
      cell: ({ row }) => <Row gap={1} wrap><Badge>{row.original.fromStageName ?? '-'}</Badge><Text>→</Text><Badge tone={stageTone(row.original.toStageId)}>{row.original.toStageName}</Badge></Row>,
    },
    { id: 'yearLevel', header: 'Year Level', enableSorting: false, accessorFn: (proposal) => proposal.yearLevel ?? '-' },
    { id: 'effectiveDate', header: 'Effective Date', accessorFn: (proposal) => proposal.effectiveDate ?? '', cell: ({ row }) => formatDate(row.original.effectiveDate) },
    {
      id: 'proposedBy', header: 'Proposed By', accessorFn: (proposal) => proposal.proposedBy ?? '-',
      cell: ({ row }) => <Stack gap={0}><Text>{row.original.proposedBy ?? '-'}</Text><Text size="xs" tone="muted">{formatDate(row.original.proposedAt)}</Text></Stack>,
    },
    { id: 'note', header: 'Note', enableSorting: false, accessorFn: (proposal) => proposal.note ?? '' },
    actionsColumn<ProposalRow>((proposal) => (canDecide ? [
      { key: 'approve', id: 'menuItemApproveProposal', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setToApprove(proposal) } },
      { key: 'reject', id: 'menuItemRejectProposal', label: 'Reject', icon: <Icon as={X} />, tone: 'danger', onSelect: () => { setToReject(proposal) } },
    ] : []), (proposal) => proposal.seminarianName),
  ]
  //#endregion

  //#region Render
  return (
    <Show when={(data?.totalCount ?? 0) > 0 || canDecide}>
      <PrimaryCard id="cardPendingProposals" title="Pending Proposals" description={canDecide ? 'Approve to change the stage, or reject with a reason.' : 'Waiting for an Admin with Formation Decisions.'} flush>
        <DataTable
          id="tblPendingProposals" columns={columns} data={data?.items ?? []} getRowId={(proposal) => String(proposal.id)} loading={isLoading || isFetching}
          error={error ? errorMessage(error) : undefined} onRetry={() => { void refetch() }} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Pending Proposals"
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <ConfirmDialog
          id="dlgApproveProposal"
          open={toApprove !== null}
          title="Approve Proposal"
          message={`Move ${toApprove?.seminarianName ?? ''} from ${toApprove?.fromStageName ?? '-'} to ${toApprove?.toStageName ?? ''}${toApprove?.yearLevel ? ` (${toApprove.yearLevel})` : ''} on ${formatDate(toApprove?.effectiveDate)}?`}
          confirmLabel="Approve"
          loading={approve.isPending}
          onConfirm={handleApprove}
          onCancel={() => { setToApprove(null) }}
        />
        <Modal
          id="dlgRejectProposal"
          open={toReject !== null}
          onClose={() => { setToReject(null) }}
          title="Reject Proposal"
          description={toReject ? `${toReject.seminarianName}: ${toReject.fromStageName ?? '-'} → ${toReject.toStageName}` : undefined}
          footer={(
            <>
              <Button id="btnSaveReject" type="submit" form="formRejectProposal" variant="danger" startIcon={<Icon as={Save} />} loading={reject.isPending}>Reject</Button>
              <Button id="btnCancelReject" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setToReject(null) }}>Cancel</Button>
            </>
          )}
        >
          <Form id="formRejectProposal" onSubmit={(e) => { void submitReject(e) }}>
            <FormTextarea control={control} id="txtaRejectReason" name="reason" label="Reason" placeholder="Enter reason" rows={4} maxLength={FORMATION_FIELD_LIMITS.reason} showCount required />
          </Form>
        </Modal>
      </PrimaryCard>
    </Show>
  )
  //#endregion
}
