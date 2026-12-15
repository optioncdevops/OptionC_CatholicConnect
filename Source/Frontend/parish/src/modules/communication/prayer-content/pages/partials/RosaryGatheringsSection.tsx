import { useCallback, useMemo, useState } from 'react'
import { Cross, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteRosaryGathering, useRosaryGatherings } from '../../hooks/usePrayerContent'
import type { RosaryGatheringRow } from '../../types/PrayerContent.types'
import { isAccessDenied, toPrayerContentQuery } from '../../utils/prayerContentUtils'
import { RosaryGatheringModal } from './RosaryGatheringModal'

interface RosaryGatheringsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Rosary Gatherings: parish gathering management showing Title, Schedule (stored in whenText), Tag, and Actions. */
export function RosaryGatheringsSection({ pageTitle, canWrite }: RosaryGatheringsSectionProps) {
  //#region Hooks
  const remove = useDeleteRosaryGathering()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<RosaryGatheringRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<RosaryGatheringRow | null>(null)
  const { data, isLoading, isFetching, error } = useRosaryGatherings(toPrayerContentQuery(state))
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: RosaryGatheringRow): RowActionItem[] => (canWrite
    ? [
        { key: 'edit', id: 'menuItemEditRosaryGathering', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
        { key: 'delete', id: 'menuItemDeleteRosaryGathering', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
      ]
    : []), [canWrite])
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
  const columns = useMemo<ColumnDef<RosaryGatheringRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    { id: 'whenText', header: 'Schedule', accessorFn: (row) => row.whenText ?? '-', enableSorting: false },
    {
      id: 'tag',
      header: 'Tag',
      accessorFn: (row) => row.tag ?? '-',
      enableSorting: false,
      cell: ({ row }) => (row.original.tag ? <Badge tone="primary">{row.original.tag}</Badge> : <Text tone="muted">-</Text>),
    },
    actionsColumn<RosaryGatheringRow>(rowActions, (row) => row.title),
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
          id="cardRosaryGatherings"
          title="Rosary Gatherings"
          description="Parish Rosary gatherings shown alongside the member Rosary guide."
          icon={<Icon as={Cross} />}
          header="band"
          actions={canWrite ? <Button id="btnAddRosaryGathering" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add</Button> : undefined}
        >
          <DataTable
            id="tblRosaryGatherings"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            exportFileName="rosary-gatherings"
            emptyTitle="No Rosary Gatherings"
            emptyDescription="Add the rosary gatherings members see on the Rosary tab."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="start" gap={2}>
                  <Text weight="semibold">{row.title}</Text>
                  {row.tag ? <Badge tone="primary">{row.tag}</Badge> : null}
                </Row>
                <Row justify="between" align="center" gap={2}>
                  <Text size="xs" tone="muted">{row.whenText ?? 'No schedule set'}</Text>
                  {canWrite ? (
                    <RowActionsMenu
                      rowDomId={`tblRosaryGatheringsRow${intToText(row.id)}`}
                      suffix={intToText(row.id)}
                      rowLabel={row.title}
                      items={rowActions(row)}
                    />
                  ) : null}
                </Row>
              </Stack>
            )}
          />
        </Card>
      </Show>
      {adding ? <RosaryGatheringModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <RosaryGatheringModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteRosaryGathering"
        open={toDelete !== null}
        title="Delete Rosary Gathering"
        message="Are you sure to delete this rosary gathering?"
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
