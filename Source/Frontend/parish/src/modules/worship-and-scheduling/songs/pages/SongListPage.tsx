import { useState } from 'react'
import { Download, ExternalLink, Eye, Layers, Music, Pencil, Play, Plus, Search, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { downloadCsv } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField, Select } from '@app/components/formControls'
import { Grid, Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, IconButton, Skeleton, Tabs, TertiaryCard, TextLink, type BadgeTone } from '@app/components/ui'
import { Card, KpiCard, RowList, type RowListItem } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { ContentPager } from '../../../communication/prayer-content/pages/partials/ContentPager'
import { useDeleteSong, useSongCategories, useSongs } from '../hooks/useSongs'
import type { SongRow } from '../types/Song.types'
import { songCategoryOptions, songLinkLabel, songsCsv } from '../utils/songUtils'

const PAGE_TITLE = 'Song Library'

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

/** The songs a page can hold, and the number a page starts with (the list is read page by page from the server). */
const SONG_PAGE_SIZES: readonly number[] = Object.freeze([10, 25, 50])
const DEFAULT_SONG_PAGE_SIZE = 10

/** The tones a category takes in turn, so the songs of one category look alike (the tile and the category chip share it). */
const CATEGORY_TONES: readonly BadgeTone[] = Object.freeze(['primary', 'info', 'success', 'warning', 'danger', 'gold'])
const categoryTone = (categoryId: number): Exclude<BadgeTone, 'neutral'> => {
  const tone = CATEGORY_TONES[categoryId % CATEGORY_TONES.length]
  return tone === undefined || tone === 'neutral' ? 'primary' : tone
}

/**
 * Song Library (legacy `song-library`): the songs of the parish as cards (or a compact list), paged, searched (prefix of the name) and sorted by name on the
 * server, with a category filter. A song is a name, a category, a link and lyrics (no file, as in the legacy); the link opens in a new tab.
 */
export default function SongListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/song-library')
  const categories = useSongCategories()
  const remove = useDeleteSong()
  const everySong = useSongs({ pageNumber: 1, pageSize: 1 })
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [view, setView] = useState('cards')
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(DEFAULT_SONG_PAGE_SIZE)
  const [toDelete, setToDelete] = useState<SongRow | null>(null)
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const { data, isLoading, error } = useSongs({
    categoryId: toPositiveInt(categoryId),
    pageNumber: pageIndex + 1,
    pageSize,
    search: term === '' ? undefined : term,
    sortBy: 'title',
    sortDescending: false,
  })
  //#endregion

  //#region Handlers
  const items = data?.items ?? []

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (items.length === 1 && pageIndex > 0) setPageIndex(pageIndex - 1)
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }

  const editSong = (row: SongRow) => { void navigate('/edit-song', { state: { id: row.id } }) }

  const toItem = (row: SongRow): RowListItem => {
    const key = intToText(row.id)
    return {
      id: key,
      primary: row.title,
      secondary: row.categoryName,
      leading: <IconBadge size="md" tone={categoryTone(row.categoryId)} icon={<Icon as={Music} />} />,
      action: (
        <Row gap={2} wrap>
          <Show when={row.link}>
            <Button id={`btnPlaySong${key}`} size="sm" variant="outline" title="Open the song link in a new tab" startIcon={<Icon as={Play} size="sm" />} onClick={() => { openInNewTab(row.link) }}>Play Song</Button>
          </Show>
          <Button id={access.canWrite ? `btnEditSong${key}` : `btnViewSong${key}`} size="sm" variant="outline" startIcon={<Icon as={access.canWrite ? Pencil : Eye} size="sm" />} onClick={() => { editSong(row) }}>{access.canWrite ? 'Edit' : 'View'}</Button>
          <Show when={access.canWrite}>
            <IconButton id={`ibtnDeleteSong${key}`} label={`Delete ${row.title}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
          </Show>
        </Row>
      ),
    }
  }
  //#endregion

  //#region Render
  const filtered = term !== '' || categoryId !== ''
  const totalSongs = everySong.data?.totalCount ?? 0
  const categoryCount = categories.data?.length ?? 0
  return (
    <Stack gap={6}>
      <Show when={error ?? categories.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? categories.error)}</Alert>
      </Show>
      <Card
        id="cardSongLibrary"
        header="band"
        title={PAGE_TITLE}
        description="Manage and organize parish songs, hymns and worship music with song links."
        icon={<Icon as={Music} />}
        actions={access.canWrite
          ? <Button id="btnAddSong" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-song') }}>Add Song</Button>
          : undefined}
      >
        <Stack gap={4}>
          <Grid cols={4}>
            <KpiCard id="kpiSongTotal" label="Total Songs" value={intToText(totalSongs)} zero={totalSongs === 0} icon={<Icon as={Music} />} tone="primary" />
            <KpiCard id="kpiSongCategories" label="Categories" value={intToText(categoryCount)} zero={categoryCount === 0} icon={<Icon as={Layers} />} tone="info" />
          </Grid>
          <Row gap={3} wrap justify="between">
            <Row gap={2}>
              <Text weight="semibold">Category</Text>
              <Select
                id="filterSongCategory"
                label="Category"
                hideLabel
                placeholder="All"
                value={categoryId}
                onChange={(value) => { setCategoryId(value ?? ''); setPageIndex(0) }}
                options={songCategoryOptions(categories.data ?? [])}
              />
            </Row>
            <Grow>
              <Grid cols={2}>
                <InputField id="txtSearchSongs" type="search" label="Search Songs" hideLabel placeholder="Search by song name..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value); setPageIndex(0) }} />
              </Grid>
            </Grow>
            <Button id="btnExportSongs" variant="outline" startIcon={<Icon as={Download} />} disabled={items.length === 0} onClick={() => { downloadCsv(songsCsv(items), 'song-library') }}>Export</Button>
            <Tabs id="tabsSongView" value={view} onChange={setView} items={[{ key: 'cards', label: 'Cards' }, { key: 'list', label: 'List' }]} />
          </Row>
          <Show when={isLoading}>
            <Skeleton />
          </Show>
          <Show when={!isLoading && items.length === 0}>
            <EmptyState title="No Songs Found" description={filtered ? 'Try a different search or category.' : access.canWrite ? 'Add the first song for your parish.' : 'No song is added yet.'} />
          </Show>
          <Show when={items.length > 0 && view === 'list'}>
            <RowList id="lstSongs" items={items.map(toItem)} />
          </Show>
          <Show when={items.length > 0 && view === 'cards'}>
            <Grid cols={5}>
              {items.map((row) => {
                const key = intToText(row.id)
                const tone = categoryTone(row.categoryId)
                return (
                  <TertiaryCard key={row.id} id={`cardSong${key}`}>
                    <Stack gap={3}>
                      <IconBadge size="xl" tone={tone} icon={<Icon as={Music} />} />
                      <Text size="md" weight="semibold" breakWords>{row.title}</Text>
                      <Row gap={2} wrap>
                        <Badge tone={tone}>{row.categoryName}</Badge>
                      </Row>
                      <Show when={row.link}>
                        <Row gap={2}>
                          <TextLink id={`lnkSong${key}`} href={row.link}>{songLinkLabel(row.link)}</TextLink>
                          <Icon as={ExternalLink} size="sm" />
                        </Row>
                      </Show>
                      <Row gap={2}>
                        <Button id={access.canWrite ? `btnEditSong${key}` : `btnViewSong${key}`} size="sm" variant="outline" startIcon={<Icon as={access.canWrite ? Pencil : Eye} size="sm" />} onClick={() => { editSong(row) }}>{access.canWrite ? 'Edit' : 'View'}</Button>
                        <Show when={access.canWrite}>
                          <IconButton id={`ibtnDeleteSong${key}`} label={`Delete ${row.title}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
                        </Show>
                      </Row>
                    </Stack>
                  </TertiaryCard>
                )
              })}
            </Grid>
          </Show>
          <ContentPager id="pgSongs" noun="songs" singularNoun="song" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} pageSizes={SONG_PAGE_SIZES} onPageChange={setPageIndex} onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }} perPageLabel="Songs Per Page" />
        </Stack>
      </Card>
      <ConfirmDialog
        id="dlgDeleteSong"
        open={toDelete !== null}
        title="Delete Song"
        message="Are you sure to delete this Song? This cannot be undone."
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
