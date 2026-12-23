import { useMemo, useState } from 'react'
import { Pencil, Play, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { emptyToUndefined } from '@app/utilities/valueConvert'
import { useDeleteParishVideo, useParishVideos } from '../../hooks/usePrayerContent'
import type { ParishVideoRow } from '../../types/PrayerContent.types'
import { isAccessDenied, videoKindLabel } from '../../utils/prayerContentUtils'
import { ParishVideoModal } from './ParishVideoModal'
import { VideoPlayerModal, canPlayInPage } from './VideoPlayerModal'

interface ParishVideosSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** Parish videos in one table, newest first; Play shows a YouTube video in the page and opens any other link in a new tab. */
export function ParishVideosSection({ pageTitle, canWrite }: ParishVideosSectionProps) {
  //#region Hooks
  const remove = useDeleteParishVideo()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [editing, setEditing] = useState<ParishVideoRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ParishVideoRow | null>(null)
  const [playing, setPlaying] = useState<ParishVideoRow | null>(null)
  const { data, isLoading, isFetching, error } = useParishVideos({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize, search: emptyToUndefined(state.search), sortBy: 'publishedOn', sortDescending: true })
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
    { id: 'title', header: 'Title', accessorFn: (row) => row.title, enableSorting: false },
    { id: 'kind', header: 'Video Type', accessorFn: (row) => videoKindLabel(row.kind), enableSorting: false },
    { id: 'publishedOn', header: 'Published On', accessorFn: (row) => formatDate(row.publishedOn), enableSorting: false },
    actionsColumn<ParishVideoRow>((row) => [
      ...((row.videoUrl ?? '').trim() === '' ? [] : [{ key: 'play', id: 'menuItemPlayParishVideo', label: 'Play', icon: <Icon as={Play} />, onSelect: () => { if (canPlayInPage(row)) setPlaying(row); else openInNewTab((row.videoUrl ?? '').trim()) } }]),
      ...(canWrite
        ? [
          { key: 'edit', id: 'menuItemEditParishVideo', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing(row) } },
          { key: 'delete', id: 'menuItemDeleteParishVideo', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!isAccessDenied(error)}>
        <DataTable
          id="tblParishVideos"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="parish-videos"
          emptyTitle="No Videos"
          emptyDescription="Add the recorded homilies and faith formation videos members see."
          toolbarActions={canWrite ? <Button id="btnAddParishVideo" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Video</Button> : undefined}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      {playing ? <VideoPlayerModal row={playing} onClose={() => { setPlaying(null) }} /> : null}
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
