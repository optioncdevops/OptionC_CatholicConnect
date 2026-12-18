import { useMemo, useState } from 'react'
import { ArrowRightLeft, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Tooltip } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { usePastorTransferList, useTransferClusters, useTransferParishes, useTransferPastors } from '../hooks/usePastorTransfer'
import type { TransferPastor, TransferTargetType } from '../types/PastorTransfer.types'
import {
  PASTOR_TRANSFER_PATHS,
  DEFAULT_TRANSFER_TYPE,
  NEW_CLUSTER_PLACEHOLDER,
  NEW_PARISH_PLACEHOLDER,
  SAME_PARISH_LABEL,
  TRANSFER_TYPE_OPTIONS,
  currentPostText,
  currentRoleValue,
  pastorRoleText,
  personName,
  toClusterOptions,
  toParishOptions,
  toPastorTransferQuery,
  toRowRoleOptions,
  toRowTargetOptions,
  toTransferMoves,
  toTransferReviewRows,
  toTransferType,
  withTransferRole,
  withTransferTarget,
  type TransferSelection,
} from '../utils/pastorTransferUtils'
import { validatePastorTransfer } from '../validators/PastorTransfer.validator'
import { PastorTransferReviewModal } from './partials/PastorTransferReviewModal'

const PAGE_TITLE = 'Pastor Transfer'

/**
 * Pastor Transfer (legacy `/pastor-transfer`): the diocese's pastors, associate pastors and assistant pastors with the parish each serves, paged, sorted and
 * searched on the server. The Type filter (script 857, replacing the parish filter) decides the list and the targets: Parish lists the people who are not posted to
 * a cluster and moves them to a parish; Cluster Parish lists the people posted to a cluster and moves them to a cluster (its main parish, recorded on the cluster).
 * A person is moved by choosing the parish or cluster and the role in the row. The choices are kept while the list is paged, sorted, searched or filtered, and one
 * Transfer button sends them all, or none when any move is refused. Read/Write only.
 */
export default function PastorTransferPage() {
  //#region Hooks
  const access = useFeatureAccess(PASTOR_TRANSFER_PATHS.list)
  const transfer = useTransferPastors()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [transferType, setTransferType] = useState<TransferTargetType>(DEFAULT_TRANSFER_TYPE)
  const [selection, setSelection] = useState<TransferSelection>(new Map())
  const [confirming, setConfirming] = useState(false)
  const [effectiveDate, setEffectiveDate] = useState('')
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = usePastorTransferList(toPastorTransferQuery(state, transferType))
  const { data: parishes, error: parishError } = useTransferParishes()
  const { data: clusters, error: clusterError } = useTransferClusters()
  const parishOptions = useMemo(() => toParishOptions(parishes ?? []), [parishes])
  const clusterOptions = useMemo(() => toClusterOptions(clusters ?? []), [clusters])
  const moves = toTransferMoves(selection)
  const reviewRows = useMemo(() => toTransferReviewRows(selection, parishOptions, clusterOptions), [selection, parishOptions, clusterOptions])
  const loadError = error ?? parishError ?? clusterError
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string | null) => {
    setTransferType(toTransferType(value))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleTransferClick = () => {
    const problem = validatePastorTransfer(moves)
    if (problem) notify.error(PAGE_TITLE, problem)
    else {
      setEffectiveDate(formatLongDate(todayIsoDate()))
      setConfirming(true)
    }
  }

  const handleConfirmTransfer = () => {
    transfer.mutate({ moves }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setSelection(new Map()); setConfirming(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setConfirming(false) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<TransferPastor>[]>(() => {
    return [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorFn: (pastor) => pastor.lastName ?? '-' },
    { id: 'parishName', header: 'Current Parish', accessorFn: currentPostText },
    { id: 'roleName', header: 'Current Role', accessorFn: pastorRoleText },
    { id: 'dateFrom', header: 'Years In Post', accessorFn: (pastor) => pastor.yearsInPost || '-' },
    ...(access.canWrite
      ? [
          {
            id: 'transferTo',
            header: 'Transfer To',
            enableSorting: false,
            meta: { system: true },
            cell: ({ row }) => {
              const type = selection.get(row.original.id)?.type ?? transferType
              return (
                <Select
                  id={`ddlTransferTo${String(row.original.id)}`}
                  label={`Transfer ${personName(row.original)} To`}
                  hideLabel
                  compact
                  clearable={false}
                  placeholder={type === 'cluster' ? NEW_CLUSTER_PLACEHOLDER : NEW_PARISH_PLACEHOLDER}
                  options={[{ value: '', label: SAME_PARISH_LABEL }, ...toRowTargetOptions(row.original, type, parishOptions, clusterOptions)]}
                  value={selection.get(row.original.id)?.targetId ?? ''}
                  onChange={(next) => { setSelection((current) => withTransferTarget(current, row.original, type, next ?? '', clusters ?? [])) }}
                />
              )
            },
          } satisfies ColumnDef<TransferPastor>,
          {
            id: 'transferRole',
            header: 'Role',
            enableSorting: false,
            meta: { system: true },
            cell: ({ row }) => !selection.has(row.original.id) ? <Text tone="subtle">-</Text> : (
              <Select
                id={`ddlTransferRole${String(row.original.id)}`}
                label={`Role Of ${personName(row.original)}`}
                hideLabel
                compact
                clearable={false}
                options={toRowRoleOptions(selection, row.original)}
                value={selection.get(row.original.id)?.roleId ?? currentRoleValue(row.original)}
                onChange={(next) => { setSelection((current) => withTransferRole(current, row.original, next ?? '')) }}
              />
            ),
          } satisfies ColumnDef<TransferPastor>,
        ]
      : []),
    ]
  }, [access.canWrite, parishOptions, clusterOptions, clusters, selection, transferType])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <>
            <Show when={moves.length > 0}>
              <Button id="btnClearTransfers" variant="outline" startIcon={<Icon as={X} />} disabled={transfer.isPending} onClick={() => { setSelection(new Map()) }}>Clear Selection</Button>
            </Show>
            <Tooltip content={moves.length === 0 ? 'Choose a new parish or cluster in a row first' : `Review and send ${String(moves.length)} ${moves.length === 1 ? 'move' : 'moves'}`}>
            <Button id="btnTransferPastors" startIcon={<Icon as={ArrowRightLeft} />} disabled={moves.length === 0} loading={transfer.isPending} onClick={handleTransferClick}>{moves.length > 0 ? `Transfer (${String(moves.length)})` : 'Transfer'}</Button>
            </Tooltip>
          </>
        ) : undefined}
      />
      <Show when={loadError}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(loadError)}</Alert>
      </Show>
      <DataTable
        id="tblPastorTransfer"
        filters={<Select id="ddlFilterType" label="Type" clearable={false} options={TRANSFER_TYPE_OPTIONS} value={transferType} onChange={handleTypeChange} />}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="pastor-transfer"
        emptyTitle="No Pastors Found"
        emptyDescription="Try a different search or type."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <PastorTransferReviewModal
        open={confirming}
        rows={reviewRows}
        effectiveDate={effectiveDate}
        loading={transfer.isPending}
        onConfirm={handleConfirmTransfer}
        onCancel={() => { setConfirming(false) }}
      />
    </Stack>
  )
  //#endregion
}
