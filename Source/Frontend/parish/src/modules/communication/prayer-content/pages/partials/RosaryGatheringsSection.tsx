import { useState } from 'react'
import { Clock, Cross, Download, Pencil, Plus, Search, Trash2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { downloadCsv } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { InputField } from '@app/components/formControls'
import { Grid, Grow, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, IconBadge, IconButton, Skeleton, TertiaryCard } from '@app/components/ui'
import { Card } from '@app/components/workspace'
import { useDebounce } from '@app/hooks/useDebounce'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteRosaryGathering, useRosaryGatherings } from '../../hooks/usePrayerContent'
import type { RosaryGatheringRow } from '../../types/PrayerContent.types'
import { isAccessDenied, rosaryGatheringsCsv } from '../../utils/prayerContentUtils'
import { CONTENT_DEFAULT_PAGE_SIZE, ContentPager } from './ContentPager'
import { RosaryGatheringModal } from './RosaryGatheringModal'

interface RosaryGatheringsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The search wait in milliseconds before the list is asked again. */
const SEARCH_DELAY_MS = 300

/** Rosary Gatherings: one card row per gathering (Title, Schedule kept in `whenText`, Tag), searched and paged on the server. */
export function RosaryGatheringsSection({ pageTitle, canWrite }: RosaryGatheringsSectionProps) {
  //#region Hooks
  const remove = useDeleteRosaryGathering()
  //#endregion

  //#region States
  const [search, setSearch] = useState('')
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(CONTENT_DEFAULT_PAGE_SIZE)
  const [editing, setEditing] = useState<RosaryGatheringRow | null>(null)
  const [adding, setAdding] = useState(false)
  const [toDelete, setToDelete] = useState<RosaryGatheringRow | null>(null)
  const term = useDebounce(search.trim(), SEARCH_DELAY_MS)
  const { data, isLoading, error } = useRosaryGatherings({ pageNumber: pageIndex + 1, pageSize, search: term === '' ? undefined : term, sortBy: 'title', sortDescending: false })
  //#endregion

  //#region Handlers
  const items = data?.items ?? []

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (items.length === 1 && pageIndex > 0) setPageIndex(pageIndex - 1)
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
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
          actions={canWrite ? <Button id="btnAddRosaryGathering" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Gathering</Button> : undefined}
        >
          <Stack gap={3}>
            <Row gap={3} wrap justify="between">
              <Grow>
                <Grid cols={3}>
                  <InputField id="txtSearchRosaryGatherings" type="search" label="Search Gatherings" hideLabel placeholder="Search gatherings by title..." startIcon={<Icon as={Search} size="sm" />} value={search} onChange={(event) => { setSearch(event.target.value); setPageIndex(0) }} />
                </Grid>
              </Grow>
              <Button id="btnExportRosaryGatherings" variant="outline" startIcon={<Icon as={Download} />} disabled={items.length === 0} onClick={() => { downloadCsv(rosaryGatheringsCsv(items), 'rosary-gatherings') }}>Export</Button>
            </Row>
            <Show when={isLoading}>
              <Skeleton />
            </Show>
            <Show when={!isLoading && items.length === 0}>
              <EmptyState title="No Rosary Gatherings" description={term === '' ? 'Add the rosary gatherings members see on the Rosary tab.' : 'Try a different title.'} />
            </Show>
            {items.map((row) => {
              const key = intToText(row.id)
              return (
                <TertiaryCard key={row.id} id={`cardRosaryGathering${key}`}>
                  <Row gap={4} wrap>
                    <IconBadge size="lg" tone="primary" icon={<Icon as={Cross} />} />
                    <Grow>
                      <Stack gap={1}>
                        <Row gap={2} wrap>
                          <Text size="md" weight="semibold" breakWords>{row.title}</Text>
                          <Show when={row.tag}>
                            <Badge tone="primary">{row.tag}</Badge>
                          </Show>
                        </Row>
                        <Row gap={2}>
                          <Icon as={Clock} size="sm" />
                          <Text size="sm" tone="muted" breakWords>{row.whenText ?? 'No schedule set'}</Text>
                        </Row>
                      </Stack>
                    </Grow>
                    <Show when={canWrite}>
                      <Row gap={2}>
                        <Button id={`btnEditRosaryGathering${key}`} size="sm" variant="outline" startIcon={<Icon as={Pencil} size="sm" />} onClick={() => { setEditing(row) }}>Edit</Button>
                        <IconButton id={`ibtnDeleteRosaryGathering${key}`} label={`Delete ${row.title}`} tip="Delete" tone="danger" icon={<Icon as={Trash2} size="sm" />} onClick={() => { setToDelete(row) }} />
                      </Row>
                    </Show>
                  </Row>
                </TertiaryCard>
              )
            })}
            <ContentPager id="pgRosaryGatherings" noun="gatherings" singularNoun="gathering" pageIndex={pageIndex} pageSize={pageSize} total={data?.totalCount ?? 0} onPageChange={setPageIndex} onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }} perPageLabel="Gatherings Per Page" />
          </Stack>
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
