import { useState } from 'react'
import { CalendarDays, Download, Pencil, Play, Plus, RefreshCw, Search, Trash2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { downloadCsv } from '@app/components/dataTable'
import { InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconButton, Skeleton, TertiaryCard } from '@app/components/ui'
import { VideoThumb } from '@app/components/prayer'
import { Card } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatDate } from '@app/utilities/dateFormat'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteParishVideo, useParishVideos } from '../../hooks/usePrayerContent'
import type { ParishVideoRow } from '../../types/PrayerContent.types'
import { isAccessDenied, VIDEO_KIND, parishVideosCsv, videoKindLabel } from '../../utils/prayerContentUtils'
import { videoThumbnailUrl } from '../../../livestream/utils/livestreamUtils'
import { CONTENT_DEFAULT_PAGE_SIZE, ContentPager } from './ContentPager'
import { ParishVideoModal } from './ParishVideoModal'
import { VideoPlayerModal, canPlayInPage } from './VideoPlayerModal'

interface ParishVideosSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

/**
 * Videos: a search box with Export and Refresh, then one row per video, newest first: a play tile, the title, the video type and the published date,
 * with View (plays the video), Edit and Delete; the pager with the row count and the rows per page at the bottom.
 */
export function ParishVideosSection({ pageTitle, canWrite }: ParishVideosSectionProps) {
  //#region Hooks
  const remove = useDeleteParishVideo()
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(CONTENT_DEFAULT_PAGE_SIZE)
  const [editing, setEditing] = useState<ParishVideoRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<ParishVideoRow | null>(null)
  const [playing, setPlaying] = useState<ParishVideoRow | null>(null)
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const { data, isLoading, isFetching, error, refetch } = useParishVideos({ pageNumber: pageIndex + 1, pageSize, search: term === '' ? undefined : term, sortBy: 'publishedOn', sortDescending: true })
  //#endregion

  //#region Handlers
  /** Plays the video inside the page when its link is a YouTube address; any other link opens in a new tab. */
  const play = (row: ParishVideoRow) => {
    const link = (row.videoUrl ?? '').trim()
    if (canPlayInPage(row)) setPlaying(row)
    else if (link !== '') openInNewTab(link)
  }
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && pageIndex > 0) setPageIndex((current) => current - 1)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  const items = data?.items ?? []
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
          actions={canWrite ? <Button id="btnAddParishVideo" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Video</Button> : undefined}
        >
          <Stack gap={3}>
            <Row gap={3} wrap>
              <Grow>
                <InputField id="txtSearchParishVideos" type="search" label="Search Videos" hideLabel placeholder="Search videos by title..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value); setPageIndex(0) }} />
              </Grow>
              <Button id="btnExportParishVideos" variant="outline" startIcon={<Icon as={Download} />} disabled={items.length === 0} onClick={() => { downloadCsv(parishVideosCsv(items), 'parish-videos') }}>Export</Button>
              <Button id="btnRefreshParishVideos" variant="outline" aria-label="Refresh" title="Refresh" loading={isFetching && !isLoading} startIcon={<Icon as={RefreshCw} />} onClick={() => { void refetch() }} />
            </Row>
            <Show when={isLoading}><Skeleton height="lg" /></Show>
            <Show when={!isLoading && !error && items.length === 0}>
              <EmptyState title="No Videos" description="Add the recorded homilies and faith formation videos members see." icon={<Icon as={Play} />} />
            </Show>
            {items.map((row) => {
              const key = intToText(row.id)
              const link = (row.videoUrl ?? '').trim()
              return (
                <TertiaryCard key={row.id} id={`cardParishVideo${key}`}>
                  <Row gap={4} wrap>
                    <VideoThumb id={`btnPlayParishVideo${key}`} label={`Play ${row.title}`} thumbnailUrl={videoThumbnailUrl(link)} disabled={link === ''} onClick={() => { play(row) }} />
                    <Grow>
                      <Stack gap={1}>
                        <Text weight="semibold">{row.title}</Text>
                        <Row gap={4} wrap>
                          <Badge tone={row.kind === VIDEO_KIND.homily ? 'primary' : 'info'}>{videoKindLabel(row.kind)}</Badge>
                          <Row gap={2}>
                            <Icon as={CalendarDays} size="sm" />
                            <Text size="sm" tone="muted">{`Published On: ${formatDate(row.publishedOn)}`}</Text>
                          </Row>
                        </Row>
                      </Stack>
                    </Grow>
                    <Row gap={2}>
                      <Button id={`btnViewParishVideo${key}`} size="sm" variant="outline" disabled={link === ''} title={link === '' ? 'No video link added' : undefined} startIcon={<Icon as={Play} size="sm" />} onClick={() => { play(row) }}>View</Button>
                      <Show when={canWrite}>
                        <Button id={`btnEditParishVideo${key}`} size="sm" variant="outline" startIcon={<Icon as={Pencil} size="sm" />} onClick={() => { setEditing(row) }}>Edit</Button>
                        <IconButton id={`ibtnDeleteParishVideo${key}`} label={`Delete ${row.title}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
                      </Show>
                    </Row>
                  </Row>
                </TertiaryCard>
              )
            })}
            <ContentPager id="pgParishVideos" noun="videos" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }} />
          </Stack>
        </Card>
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






