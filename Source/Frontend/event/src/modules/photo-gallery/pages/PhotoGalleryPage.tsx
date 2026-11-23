import { useState } from 'react'
import { ArrowLeftRight, ImageOff } from 'lucide-react'
import { useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { SegmentedControl } from '@app/components/form'
import { Grid, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, PrimaryCard, ConfirmDialog, EmptyState, Icon, PageSpinner, Spinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { useDeletePhoto, usePhotoList } from '../hooks/usePhotoGallery'
import type { EventPhoto, PhotoGalleryState, PhotoOrder } from '../types/PhotoGallery.types'
import { INITIAL_GALLERY_STATE, PHOTO_ORDERS, eventIdFromQuery, toPhotoQuery } from '../utils/photoGalleryUtils'
import { PhotoEventPicker } from './partials/PhotoEventPicker'
import { PhotoLockNotice } from './partials/PhotoLockNotice'
import { PhotoTile } from './partials/PhotoTile'
import { PhotoUploadCard } from './partials/PhotoUploadCard'
import { PhotoViewerModal } from './partials/PhotoViewerModal'

const PAGE_TITLE = 'Photo Gallery'

/**
 * Photo Gallery: the photos of one event of the signed-in user's parish, newest first (or oldest first), paged on the server. The event comes
 * from the address (`/photo-gallery?eventId=12`); without it the page shows the event picker (searched on the server). Every photo opens large in
 * the viewer. Upload and Delete show only with Write, for an event that is not Completed and whose Photo Gallery module is on.
 */
export default function PhotoGalleryPage() {
  //#region Hooks
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/photo-gallery')
  const remove = useDeletePhoto()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<PhotoGalleryState>(INITIAL_GALLERY_STATE)
  const [toView, setToView] = useState<EventPhoto | null>(null)
  const [toDelete, setToDelete] = useState<EventPhoto | null>(null)
  const { data, isLoading, isFetching, error } = usePhotoList(toPhotoQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  const photos = data?.items ?? []
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_GALLERY_STATE)
    setParams({ eventId: String(id) })
  }

  const changeOrder = (order: PhotoOrder) => { setState((current) => ({ ...current, order, pageIndex: 0 })) }

  const confirmDelete = () => {
    if (!toDelete || eventId === undefined) return
    const lastOnPage = photos.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuPhotoGalleryMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <PhotoEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined && isLoading}>
        <PageSpinner />
      </Show>
      <Show when={eventId !== undefined && error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      {eventId !== undefined && data && (
        <Stack gap={6}>
          <EventBand id="txtPhotoEventName" eventId={eventId} name={data.eventName} />
          <PhotoLockNotice pageTitle={PAGE_TITLE} isCompleted={data.isCompleted} isModuleEnabled={data.isModuleEnabled} />
          <Show when={canChange}>
            <PhotoUploadCard eventId={eventId} stored={data.totalCount} pageTitle={PAGE_TITLE} onUploaded={() => { setState((current) => ({ ...current, order: 'newest', pageIndex: 0 })) }} />
          </Show>
          <PrimaryCard
            title="Photos"
            actions={(
              <Row gap={3}>
                <Show when={isFetching}>
                  <Spinner label="Loading Photos" />
                </Show>
                <SegmentedControl id="rdoPhotoOrder" label="Order" options={[...PHOTO_ORDERS]} value={state.order} onChange={changeOrder} />
              </Row>
            )}
          >
            <Show when={photos.length === 0}>
              <EmptyState title="No Photos Yet" description={canChange ? 'Upload the first photos of this event.' : 'This event has no photos.'} icon={<Icon as={ImageOff} />} />
            </Show>
            <Show when={photos.length > 0}>
              <Stack gap={4}>
                <Grid cols={4}>
                  {photos.map((photo) => (
                    <PhotoTile key={photo.id} eventId={eventId} photo={photo} canDelete={canChange} onView={setToView} onDelete={setToDelete} />
                  ))}
                </Grid>
                <DataTablePagination
                  id="galleryPhotos"
                  pageIndex={state.pageIndex}
                  pageSize={state.pageSize}
                  total={data.totalCount}
                  onPageChange={(pageIndex) => { setState((current) => ({ ...current, pageIndex })) }}
                  onPageSizeChange={(pageSize) => { setState((current) => ({ ...current, pageSize, pageIndex: 0 })) }}
                />
              </Stack>
            </Show>
          </PrimaryCard>
          {toView && <PhotoViewerModal eventId={eventId} photo={toView} photos={photos} onChange={setToView} onClose={() => { setToView(null) }} />}
        </Stack>
      )}
      <ConfirmDialog
        id="dlgDeletePhoto"
        open={toDelete !== null}
        title="Delete Photo"
        message="This Photo Will Be Removed From The Gallery Of This Event. This Cannot Be Undone."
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
