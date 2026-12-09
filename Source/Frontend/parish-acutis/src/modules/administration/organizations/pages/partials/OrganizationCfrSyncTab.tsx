import { useMemo, useState, type ReactNode } from 'react'
import { CircleCheck, CircleX, Clock, List, RefreshCw, UsersRound } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, BlockingLoader, Button, ConfirmDialog, ButtonNavbar, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCfrSyncList, useCfrSyncStatus, useRunCfrSync, useSetCfrEnabled } from '../../hooks/useOrganizations'
import type { CfrStatusTabKey, CfrSyncListQuery, CfrSyncRow } from '../../types/Organization.types'
import { CFR_FAILED_STATUS, CFR_YET_TO_SYNC_STATUS, cfrEntityLabel, cfrProductStatuses, cfrProductSwitches, cfrStatusOfTab, cfrStatusTabItems, cfrStatusTone, toCfrRetryInput } from '../../utils/organizationUtils'

/** The icon of each status button, by key (chosen here, in code). */
const STATUS_ICONS: Record<CfrStatusTabKey, ReactNode> = {
  all: <Icon as={List} />,
  synced: <Icon as={CircleCheck} />,
  failed: <Icon as={CircleX} />,
  yetToSync: <Icon as={Clock} />,
}

export interface OrganizationCfrSyncTabProps {
  /** The organisation being edited. */
  organizationId: number
  /** False for a role that may only read: the status and the table are shown, the switch and the buttons are not. */
  canWrite: boolean
  /** The title of the page: the title of every toast and of the alerts (rule F-11). */
  pageTitle: string
}

/**
 * The CFR Sync tab of the edit page of an organisation: one Enable CFR switch per product, Event and Donor (turning one on sends the organisation and its primary administrator to
 * that product only; a product enabled later is sent what it has not received yet, the other product is not sent again), the overall status
 * with the counts of synced, failed and not yet synced rows, Sync Users (sends the users that are not synced yet) and the table of who is migrated: the organisation and each
 * of its users with the status of the latest push, searched and sorted on the server, with Retry on a refused row. Every text of an outcome is the API's own message (rule F-11);
 * once a product has accepted the organisation the API ignores turning that product off, so its switch is locked then.
 */
export function OrganizationCfrSyncTab({ organizationId, canWrite, pageTitle }: OrganizationCfrSyncTabProps) {
  //#region Hooks
  const status = useCfrSyncStatus(organizationId)
  const setEnabled = useSetCfrEnabled()
  const run = useRunCfrSync()
  const { mutate: mutateRun, isPending: runPending } = run
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [confirmSync, setConfirmSync] = useState(false)
  const [statusTab, setStatusTab] = useState<CfrStatusTabKey>('all')
  const query: CfrSyncListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    status: cfrStatusOfTab(statusTab),
  }
  const rows = useCfrSyncList(organizationId, query)
  //#endregion

  //#region Handlers
  /** A status tab filters the table on the server and returns it to the first page; the search text stays. */
  const chooseStatusTab = (next: CfrStatusTabKey) => {
    setStatusTab(next)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const onToggle = (productId: number, isEnabled: boolean) => {
    setEnabled.mutate({ organizationId, isEnabled, productId }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onSyncUsers = () => {
    run.mutate({ organizationId }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmSync(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmSync(false) },
    })
  }

  //#endregion

  //#region Columns
  /** The actions column is shown only when a row on this page can be retried or synced; otherwise it would be an empty strip before Type. */
  const hasActionableRow = canWrite && (rows.data?.items ?? []).some((row) => row.status === CFR_FAILED_STATUS || row.status === CFR_YET_TO_SYNC_STATUS)
  const columns = useMemo<ColumnDef<CfrSyncRow>[]>(() => [
    { id: 'type', header: 'Type', accessorFn: (row) => cfrEntityLabel(row.entityType) },
    { id: 'name', header: 'Name', accessorFn: (row) => row.displayName ?? '-' },
    { id: 'email', header: 'Email', accessorFn: (row) => row.email ?? '-' },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => row.status,
      cell: ({ row }) => (
        <Row gap={2} wrap>
          {cfrProductStatuses(row.original).map((badge) => (
            <Badge key={badge.product ?? 'all'} tone={cfrStatusTone(badge.status)} dot>{badge.product ? `${badge.product}: ${badge.status}` : badge.status}</Badge>
          ))}
        </Row>
      ),
    },
    { id: 'processedDate', header: 'Last Synced', accessorFn: (row) => formatUtcDateTime(row.processedDate) },
    { id: 'error', header: 'Error', accessorFn: (row) => row.errorMessage ?? '-', enableSorting: false },
    ...(hasActionableRow
      ? [actionsColumn<CfrSyncRow>((row) => (row.status === CFR_FAILED_STATUS || row.status === CFR_YET_TO_SYNC_STATUS
          ? [{
              key: 'sync',
              id: row.status === CFR_FAILED_STATUS ? 'menuItemRetryCfrRow' : 'menuItemSyncCfrRow',
              label: row.status === CFR_FAILED_STATUS ? 'Retry' : 'Sync',
              icon: <Icon as={RefreshCw} />,
              disabled: runPending,
              onSelect: () => {
                mutateRun(toCfrRetryInput(organizationId, row), {
                  onSuccess: (result) => { notify.result(pageTitle, result) },
                  onError: (e) => { notify.failure(pageTitle, e) },
                })
              },
            }]
          : []))]
      : []),
  ], [hasActionableRow, runPending, mutateRun, organizationId, pageTitle])
  //#endregion

  //#region Render
  const overview = status.data
  return (
    <PrimaryCard
      id="sectionCfrSync"
      title="CFR Sync"
      description="Send this organization and its users to CFR."
      actions={
        <Show when={canWrite && overview?.isEnabled}>
          <Button id="btnSyncCfrUsers" variant="outline" size="sm" startIcon={<Icon as={UsersRound} />} loading={run.isPending} disabled={setEnabled.isPending} onClick={() => { setConfirmSync(true) }}>Sync Users</Button>
        </Show>
      }
    >
      {status.isLoading && <Skeleton height="lg" />}
      {status.error && <Alert tone="danger" title={pageTitle}>{errorMessage(status.error)}</Alert>}
      {overview && (
        <Stack gap={4}>
          <Grid cols={2}>
            {cfrProductSwitches(overview).map((product) => (
              <CommonSwitch
                key={product.productId}
                name={`chkEnableCfr${product.name}`}
                label={`Enable ${product.name} CFR`}
                helperText={product.migrated ? `This organization is synced with ${product.name} CFR and cannot be switched off.` : (!product.enabled && !product.hasAccess ? `Turn on ${product.name === 'Event' ? 'Event' : 'DMS'} access for this organization before enabling ${product.name} CFR.` : overview.hasPrimaryAdmin ? `The first user sent to ${product.name} CFR is ${overview.adminName ?? ''} (${overview.adminEmail ?? ''}).` : 'An administrator user with an email address is needed before CFR can be enabled.')}
                checked={product.enabled}
                disabled={!canWrite || setEnabled.isPending || run.isPending || (!product.enabled && (!overview.hasPrimaryAdmin || !product.hasAccess)) || (product.enabled && product.migrated)}
                onCheckedChange={(isEnabled) => { onToggle(product.productId, isEnabled) }}
              />
            ))}
          </Grid>
          <Show when={setEnabled.isPending || run.isPending}>
            <BlockingLoader label="Syncing With CFR" />
          </Show>
          <Show when={overview.isEnabled}>
          <ButtonNavbar id="navCfrStatus" ariaLabel="Choose Status" value={statusTab} onChange={chooseStatusTab} items={cfrStatusTabItems(overview).map((item) => ({ key: item.key, id: item.id, label: item.label, icon: STATUS_ICONS[item.key] }))} />
          <Show when={rows.error}>
            <Alert tone="danger" title={pageTitle}>{errorMessage(rows.error)}</Alert>
          </Show>
          <DataTable
            id="tblCfrSync"
            level="secondary"
            columns={columns}
            data={rows.data?.items ?? []}
            getRowId={(row) => `${row.entityType}-${row.identifier}`}
            loading={rows.isLoading || rows.isFetching || run.isPending}
            exportFileName="cfr-sync"
            emptyTitle="No Users Found"
            emptyDescription="No user of this organization can be sent to CFR yet."
            server={{ total: rows.data?.totalCount ?? 0, state, onStateChange: setState }}
          />
          </Show>
        </Stack>
      )}
      <ConfirmDialog
        id="dlgSyncCfrUsers"
        open={confirmSync}
        title="Sync Users"
        message="The users that are not synced yet will be sent to CFR. Users already synced are skipped."
        confirmLabel="Sync Users"
        loading={run.isPending}
        onConfirm={onSyncUsers}
        onCancel={() => { setConfirmSync(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
