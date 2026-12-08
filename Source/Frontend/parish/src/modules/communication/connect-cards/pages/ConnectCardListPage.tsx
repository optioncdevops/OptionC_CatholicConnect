import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useConnectCardOptions, useConnectCards, useDeleteConnectCard } from '../hooks/useConnectCards'
import type { ConnectCardRow } from '../types/ConnectCard.types'
import { lookupOptions, toConnectCardQuery } from '../utils/connectCardUtils'

const PAGE_TITLE = 'Connect Cards'

/**
 * Connect Cards (legacy `connect-cards`): the cards the signed-in user may see (P58: the Admin and the Pastor every card, the author his own, the others the
 * current cards addressed to their role), paged on the server with a Type filter and a name search (contains, as the legacy filter); View opens the card,
 * Edit and Delete only for the author.
 */
export default function ConnectCardListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/connect-cards')
  const options = useConnectCardOptions()
  const remove = useDeleteConnectCard()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [typeId, setTypeId] = useState('')
  const [toDelete, setToDelete] = useState<ConnectCardRow | null>(null)
  const { data, isLoading, isFetching, error } = useConnectCards(toConnectCardQuery(typeId, state))
  //#endregion

  //#region Handlers
  const changeType = (value: string | null) => {
    setTypeId(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ConnectCardRow>[]>(() => [
    { id: 'name', header: 'Card Name', accessorKey: 'name' },
    { id: 'type', header: 'Card Type', accessorKey: 'typeName' },
    { id: 'showTo', header: 'Show To', accessorFn: (row) => row.showTo ?? '-', enableSorting: false },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => formatDate(row.dateTo), enableSorting: false },
    actionsColumn<ConnectCardRow>((row) => [
      { key: 'view', id: 'menuItemViewConnectCard', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/connect-card', { state: { id: row.id } }) } },
      ...(access.canWrite && row.canEdit
        ? [
            { key: 'edit', id: 'menuItemEditConnectCard', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-connect-card', { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteConnectCard', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddConnectCard" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-connect-card') }}>Add Connect Card</Button>
          </Show>
        }
      />
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCardType" label="Card Type" placeholder="All" value={typeId} onChange={changeType} options={lookupOptions(options.data?.types ?? [])} hint="Clear the type to show every card." />
      </FilterBar>
      <DataTable
        id="tblConnectCards"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/connect-card', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="connect-cards"
        emptyTitle="No Connect Cards Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first card.' : 'There is no current card for you.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteConnectCard"
        open={toDelete !== null}
        title="Delete Connect Card"
        message="Are you sure to delete this Connect Card? This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}