import { useCallback, useMemo, useState } from 'react'
import { ExternalLink, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, TextLink } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteResource, useResources } from '../../hooks/usePrayerContent'
import type { ResourceRow } from '../../types/PrayerContent.types'
import { isAccessDenied, resourceKindLabel, toPrayerContentQuery } from '../../utils/prayerContentUtils'
import { ResourceModal } from './ResourceModal'

interface ResourcesSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Resources: Title, Type (External Link / Parish Item), short Open link action, and Sort Order kept in the Resource modal editor. */
export function ResourcesSection({ pageTitle, canWrite }: ResourcesSectionProps) {
  //#region Hooks
  const remove = useDeleteResource()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<ResourceRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ResourceRow | null>(null)
  const { data, isLoading, isFetching, error } = useResources(toPrayerContentQuery(state))
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: ResourceRow): RowActionItem[] => (canWrite && !row.isChurchWide
    ? [
        { key: 'edit', id: 'menuItemEditResource', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
        { key: 'delete', id: 'menuItemDeleteResource', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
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
  const columns = useMemo<ColumnDef<ResourceRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    {
      id: 'kind',
      header: 'Type',
      accessorFn: (row) => resourceKindLabel(row.kind),
      cell: ({ row }) => (
        <Row gap={2} wrap>
          <Badge tone={row.original.kind === 1 ? 'info' : 'primary'}>
            {resourceKindLabel(row.original.kind)}
          </Badge>
          {row.original.isChurchWide ? <Badge tone="neutral">Church-Wide</Badge> : null}
        </Row>
      ),
    },
    {
      id: 'url',
      header: 'Link',
      accessorFn: (row) => row.url ?? '-',
      enableSorting: false,
      cell: ({ row }) => (row.original.url ? <TextLink id={`lnkResourceOpen${intToText(row.original.id)}`} href={row.original.url}>Open</TextLink> : <Text tone="muted">-</Text>),
    },
    actionsColumn<ResourceRow>(rowActions, (row) => row.title),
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
          id="cardResources"
          title="Resources"
          description="Manage external links and parish items shown to members."
          icon={<Icon as={ExternalLink} />}
          header="band"
          actions={canWrite ? <Button id="btnAddResource" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add</Button> : undefined}
        >
          <DataTable
            id="tblResources"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            exportFileName="resources"
            emptyTitle="No Resources"
            emptyDescription="Add the external links and parish items members see."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="start" gap={2}>
                  <Text weight="semibold">{row.title}</Text>
                  <Badge tone={row.kind === 1 ? 'info' : 'primary'}>{resourceKindLabel(row.kind)}</Badge>
                </Row>
                <Row justify="between" align="center" gap={2}>
                  {row.url ? <TextLink id={`lnkMobileResourceOpen${intToText(row.id)}`} href={row.url}>Open</TextLink> : <Text size="xs" tone="muted">No link</Text>}
                  {canWrite && !row.isChurchWide ? (
                    <RowActionsMenu
                      rowDomId={`tblResourcesRow${intToText(row.id)}`}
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
      {adding ? <ResourceModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <ResourceModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteResource"
        open={toDelete !== null}
        title="Delete Resource"
        message="Are you sure to delete this resource?"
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
