import { useCallback, useMemo, useState } from 'react'
import { ExternalLink, Pencil, Play, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, RowActionsMenu, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { formatDate } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteParishVideo, useParishVideos } from '../../hooks/usePrayerContent'
import type { ParishVideoRow } from '../../types/PrayerContent.types'
import { isAccessDenied, VIDEO_KIND, durationLabel, toPrayerContentQuery, videoKindLabel } from '../../utils/prayerContentUtils'
import { ParishVideoModal } from './ParishVideoModal'

interface ParishVideosSectionProps {
  pageTitle: string
  canWrite: boolean
}

/**
 * Videos: Recorded Homilies and Faith Formation Videos in one server-paged list with Title, Video Type, Length, Published On,
 * Preview action (opening the video URL in a new tab), and Edit/Delete actions. Long URLs remain out of the grid.
 */
export function ParishVideosSection({ pageTitle, canWrite }: ParishVideosSectionProps) {
  //#region Hooks
  const remove = useDeleteParishVideo()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<ParishVideoRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ParishVideoRow | null>(null)
  const { data, isLoading, isFetching, error } = useParishVideos(toPrayerContentQuery(state))
  //#endregion

  //#region Functions
  const rowActions = useCallback((row: ParishVideoRow): RowActionItem[] => [
    {
      key: 'preview',
      id: 'menuItemPreviewParishVideo',
      label: 'Preview',
      icon: <Icon as={ExternalLink} />,
      disabled: !(row.videoUrl ?? '').trim(),
      disabledReason: 'No video link added',
      onSelect: () => {
        if (row.videoUrl) openInNewTab(row.videoUrl)
      },
    },
    ...(canWrite
      ? [
          { key: 'edit', id: 'menuItemEditParishVideo', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteParishVideo', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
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
  const columns = useMemo<ColumnDef<ParishVideoRow>[]>(() => [
    { id: 'title', header: 'Title', accessorKey: 'title' },
    {
      id: 'kind',
      header: 'Video Type',
      accessorFn: (row) => videoKindLabel(row.kind),
      cell: ({ row }) => (
        <Badge tone={row.original.kind === VIDEO_KIND.homily ? 'primary' : 'info'}>
          {videoKindLabel(row.original.kind)}
        </Badge>
      ),
    },
    { id: 'duration', header: 'Length', accessorFn: (row) => durationLabel(row.durationSeconds), enableSorting: false },
    { id: 'publishedOn', header: 'Published On', accessorFn: (row) => formatDate(row.publishedOn) },
    actionsColumn<ParishVideoRow>(rowActions, (row) => row.title),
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
          id="cardParishVideos"
          title="Videos"
          description="Recorded homilies and faith formation videos displayed on Livestream & Videos."
          icon={<Icon as={Play} />}
          header="band"
          actions={canWrite ? <Button id="btnAddParishVideo" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add</Button> : undefined}
        >
          <DataTable
            id="tblParishVideos"
            embedded
            columns={columns}
            data={data?.items ?? []}
            getRowId={(row) => String(row.id)}
            loading={isLoading || isFetching}
            exportFileName="parish-videos"
            emptyTitle="No Videos"
            emptyDescription="Add the recorded homilies and faith formation videos members see."
            server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            mobileCard={(row) => (
              <Stack gap={2}>
                <Row justify="between" align="start" gap={2}>
                  <Text weight="semibold">{row.title}</Text>
                  <Badge tone={row.kind === VIDEO_KIND.homily ? 'primary' : 'info'}>{videoKindLabel(row.kind)}</Badge>
                </Row>
                <Row justify="between" align="center" gap={2}>
                  <Text size="xs" tone="muted">{`${durationLabel(row.durationSeconds)} · ${formatDate(row.publishedOn)}`}</Text>
                  <RowActionsMenu
                    rowDomId={`tblParishVideosRow${intToText(row.id)}`}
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
      {adding ? <ParishVideoModal pageTitle={pageTitle} row={null} onClose={() => { setAdding(false) }} /> : null}
      {editing ? <ParishVideoModal pageTitle={pageTitle} row={editing} onClose={() => { setEditing(null) }} /> : null}
      <ConfirmDialog
        id="dlgDeleteParishVideo"
        open={toDelete !== null}
        title="Delete Video"
        message="Are you sure to delete this video?"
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
