import { useState } from 'react'
import { ImageOff, UploadCloud } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTablePagination } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { SegmentedControl, FormPanelSection } from '@app/components/form'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, SecondaryCard, ConfirmDialog, EmptyState, Icon, PageSpinner, Spinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeletePhoto, usePhotoList } from '../../hooks/usePhotoGallery'
import type { EventPhoto, PhotoGalleryState, PhotoOrder } from '../../types/PhotoGallery.types'
import { INITIAL_GALLERY_STATE, PHOTO_ORDERS, toPhotoQuery } from '../../utils/photoGalleryUtils'
import { PhotoLockNotice } from './PhotoLockNotice'
import { PhotoTile } from './PhotoTile'
import { PhotoUploadModal } from './PhotoUploadModal'
import { PhotoViewerModal } from './PhotoViewerModal'

export interface PhotoGalleryPanelProps {
  /** The event whose photos are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Photo Gallery section of the Photos And Live Streaming page: the photos of one event, newest first (or oldest first), paged on the server. Every photo opens large in
 * the viewer. Upload and Delete show only with Write, for an event that is not Completed and whose Photo Gallery module is on.
 */
export function PhotoGalleryPanel({ eventId, pageTitle }: PhotoGalleryPanelProps) {
  //#region Hooks
  const access = useFeatureAccess('/photo-gallery')
  const remove = useDeletePhoto()
  //#endregion

  //#region States
  const [state, setState] = useState<PhotoGalleryState>(INITIAL_GALLERY_STATE)
  const [toView, setToView] = useState<EventPhoto | null>(null)
  const [toDelete, setToDelete] = useState<EventPhoto | null>(null)
  const [uploading, setUploading] = useState(false)
  const { data, isLoading, isFetching, error } = usePhotoList(toPhotoQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  const photos = data?.items ?? []
  //#endregion

  //#region Handlers
  const changeOrder = (order: PhotoOrder) => { setState((current) => ({ ...current, order, pageIndex: 0 })) }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = photos.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <FormPanelSection id="sectionPhotoGallery" title="Photo Gallery">
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      {data && (
        <Stack gap={4}>
          <PhotoLockNotice pageTitle={pageTitle} isCompleted={data.isCompleted} isModuleEnabled={data.isModuleEnabled} />
          <SecondaryCard
            actions={(
              <Row gap={3}>
                <Show when={isFetching}>
                  <Spinner label="Loading Photos" />
                </Show>
                <Show when={canChange}>
                  <Button startIcon={<Icon as={UploadCloud} />} onClick={() => { setUploading(true) }}>Upload Photo</Button>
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
          </SecondaryCard>
          {uploading && <PhotoUploadModal eventId={eventId} stored={data.totalCount} pageTitle={pageTitle} onUploaded={() => { setState((current) => ({ ...current, order: 'newest', pageIndex: 0 })) }} onClose={() => { setUploading(false) }} />}
          {toView && <PhotoViewerModal eventId={eventId} photo={toView} photos={photos} onChange={setToView} onClose={() => { setToView(null) }} />}
        </Stack>
      )}
      <ConfirmDialog
        id="dlgDeletePhoto"
        open={toDelete !== null}
        title="Delete Photo"
        message="Are you sure to delete this Photo from the gallery of this event? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </FormPanelSection>
  )
  //#endregion
}
