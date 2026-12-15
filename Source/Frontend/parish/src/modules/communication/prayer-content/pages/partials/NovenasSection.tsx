import { useCallback, useMemo, useState } from 'react'
import { Eye, Flame, Pencil, Plus, Trash2, Users } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteNovena, useNovenaMembers, useNovenas } from '../../hooks/usePrayerContent'
import type { NovenaRow } from '../../types/PrayerContent.types'
import { isAccessDenied, toPrayerContentQuery } from '../../utils/prayerContentUtils'
import { ContentDetailModal } from './ContentDetailModal'
import { ContentPeopleModal } from './ContentPeopleModal'
import { NovenaModal } from './NovenaModal'

interface NovenasSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Novenas: Title, Start Date, End Date, clickable Members count opening the roster, Status badge, and View (full prayer) / Edit / Delete. */
export function NovenasSection({ pageTitle, canWrite }: NovenasSectionProps) {
  //#region Hooks
  const remove = useDeleteNovena()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [viewing, setViewing] = useState<NovenaRow | null>(null)
  const [editing, setEditing] = useState<NovenaRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<NovenaRow | null>(null)
  const [membersOf, setMembersOf] = useState<NovenaRow | null>(null)
  const { data, isLoading, isFetching, error } = useNovenas(toPrayerContentQuery(state))
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: NovenaRow): RowActionItem[] => [
    { key: 'view', id: 'menuItemViewNovena', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
    ...(canWrite
      ? [
          { key: 'edit', id: 'menuItemEditNovena', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteNovena', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : []),
  ], [canWrite])
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<NovenaRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'startDate', header: 'Start Date', accessorFn: (row) => formatDate(row.startDate) },
    { id: 'endDate', header: 'End Date', accessorFn: (row) => formatDate(row.endDate), enableSorting: false },
    {
      id: 'memberCount',
      header: 'Members',
      accessorKey: 'memberCount',
      enableSorting: false,
      cell: ({ row }) => (
        <Button
          id={`btnNovenaMembersCount${intToText(row.original.id)}`}
          size="xs"
          variant="secondary"
          startIcon={<Icon as={Users} size="xs" />}
          onClick={() => { setMembersOf(row.original) }}
        >
          {intToText(row.original.memberCount)}
        </Button>
      ),
    },
    {
      id: 'isActive',
      header: 'Status',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      enableSorting: false,
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'}>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<NovenaRow>(rowActions, (row) => row.title),
  ], [rowActions])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <Card
          id="cardNovenas"
          title="Novenas"
          description="Create and manage parish novenas shown to members alongside church-wide novenas."
          icon={<Icon as={Flame} />}
          header="band"
          actions={canWrite ? <Button id="btnAddNovena" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add</Button> : undefined}
        >
          <DataTable
            id="tblNovenas"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            onRowClick={(row) => { setViewing(row) }}
            loading={isLoading || isFetching}
            exportFileName="novenas"
            emptyTitle="No Novenas"
            emptyDescription="Add the novenas your parish prays together."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="start" gap={2}>
                  <Stack gap={0}>
                    <Text weight="semibold">{row.title}</Text>
                    <Text size="xs" tone="muted">{`${formatDate(row.startDate)} – ${formatDate(row.endDate)}`}</Text>
                  </Stack>
                  <Badge tone={row.isActive ? 'success' : 'neutral'}>{row.isActive ? 'Active' : 'Inactive'}</Badge>
                </Row>
                <Row justify="between" align="center" gap={2}>
                  <Button
                    id={`btnMobileNovenaMembersCount${intToText(row.id)}`}
                    size="xs"
                    variant="secondary"
                    startIcon={<Icon as={Users} size="xs" />}
                    onClick={() => { setMembersOf(row) }}
                  >
                    {`${intToText(row.memberCount)} members`}
                  </Button>
                  <RowActionsMenu
                    rowDomId={`tblNovenasRow${intToText(row.id)}`}
                    suffix={intToText(row.id)}
                    rowLabel={row.title}
                    items={rowActions(row)}
                  />
                </Row>
              </Stack>
            )}
          />
        </Card>
      </Show>
      {viewing ? (
        <ContentDetailModal
          id="dlgViewNovena"
          title={viewing.title}
          description={`${formatDate(viewing.startDate)} – ${formatDate(viewing.endDate)}`}
          icon={<Icon as={Flame} />}
          onClose={() => { setViewing(null) }}
          facts={[
            { id: 'txtNovenaDetailStart', label: 'Start Date', value: formatDate(viewing.startDate) },
            { id: 'txtNovenaDetailEnd', label: 'End Date', value: formatDate(viewing.endDate) },
            { id: 'txtNovenaDetailStatus', label: 'Status', value: viewing.isActive ? 'Active' : 'Inactive' },
            { id: 'txtNovenaDetailMembers', label: 'Members', value: intToText(viewing.memberCount) },
            { id: 'txtNovenaDetailNote', label: 'Note', value: viewing.note },
            { id: 'txtNovenaDetailFeastNote', label: 'Feast Note', value: viewing.feastNote },
          ]}
          blocks={[{ id: 'txtNovenaDetailPrayer', label: 'Novena Prayer', value: viewing.prayer }]}
        />
      ) : null}
      {adding ? <NovenaModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <NovenaModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      {membersOf ? <ContentPeopleModal pageTitle={pageTitle} title="Novena Members" recordId={membersOf.id} usePeople={useNovenaMembers} onClose={() => { setMembersOf(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteNovena"
        open={toDelete !== null}
        title="Delete Novena"
        message="Are you sure to delete this novena?"
        recordName={toDelete?.title}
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
