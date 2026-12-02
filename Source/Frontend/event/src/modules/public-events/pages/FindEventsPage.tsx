import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { Eye } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { TextField } from '@app/components/form'
import { Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { usePublicEventList } from '../hooks/usePublicEvents'
import { PUBLIC_FILE_KIND } from '../types/PublicEvent.types'
import { eventDatesText } from '../utils/publicEventUtils'
import { PublicEventImage } from './partials/PublicEventImage'

const PAGE_TITLE = 'Find Events'

/**
 * The events a visitor or a signed-in member can see (`/find-events`): the public events that have not ended, searched by name on the server and paged. A card shows the picture, the
 * name, when and where; View Details opens the full page of the event from its encrypted address, where the tickets can be bought while registration is open.
 */
export default function FindEventsPage() {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  const [text, setText] = useState('')
  const [pageIndex, setPageIndex] = useState(0)
  const [pageSize, setPageSize] = useState(9)
  const search = useDebounce(text.trim(), appConfig.searchDebounceMs)
  const events = usePublicEventList({ pageNumber: pageIndex + 1, pageSize, search: search === '' ? undefined : search })
  //#endregion

  //#region Render
  const items = events.data?.items ?? []
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <TextField id="txtFindEventSearch" label="Search Events" hideLabel type="search" placeholder="Search Events By Name" value={text} onChange={(e) => { setText(e.target.value); setPageIndex(0) }} autoComplete="off" />
      <Show when={events.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(events.error)}</Alert>
      </Show>
      <Show when={events.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={events.data && items.length === 0}>
        <EmptyState title="No Events Found" description="There are no events open to the public right now. Try a different search." />
      </Show>
      <Show when={items.length > 0}>
        <Grid cols={3}>
          {items.map((event) => (
            <PrimaryCard key={event.id} title={event.name}>
              <Stack gap={3}>
                <Show when={event.coverImageId !== null}>
                  <PublicEventImage id={`imgFindEvent${String(event.id)}`} eventId={event.id} kind={PUBLIC_FILE_KIND.image} fileId={event.coverImageId ?? 0} alt={event.name} aspect="photo" showCaption={false} />
                </Show>
                <Text id={`txtFindEventWhen${String(event.id)}`} weight="semibold">{eventDatesText(event)}</Text>
                <Text id={`txtFindEventWhere${String(event.id)}`} tone="muted">{[event.locationName, event.parishName].filter((part) => part !== '').join(' - ')}</Text>
                <Button id={`btnViewEvent${String(event.id)}`} startIcon={<Icon as={Eye} />} onClick={() => { void navigate(`/registration?e=${encodeURIComponent(event.linkToken)}`) }}>View Details</Button>
              </Stack>
            </PrimaryCard>
          ))}
        </Grid>
        <DataTablePagination
          id="findEvents"
          pageIndex={pageIndex}
          pageSize={pageSize}
          total={events.data?.totalCount ?? 0}
          onPageChange={setPageIndex}
          onPageSizeChange={(size) => { setPageSize(size); setPageIndex(0) }}
        />
      </Show>
    </Stack>
  )
  //#endregion
}
