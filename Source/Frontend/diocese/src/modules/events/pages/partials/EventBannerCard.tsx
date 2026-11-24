import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { EventBannerTile } from '../../components/EventImageTile'
import { useRemoveEventBanner, useUploadEventBanner } from '../../hooks/useEvents'
import { EVENT_FILE_LIMITS } from '../../validators/Event.validator'

export interface EventBannerCardProps {
  eventId: number
  hasBanner: boolean
  bannerName: string | null
  canWrite: boolean
  pageTitle: string
}

/** The banner of a saved event: the current image, Upload Banner (JPEG or PNG of at most 5 MB, replacing the current one) and Remove Banner after a confirmation. */
export function EventBannerCard({ eventId, hasBanner, bannerName, canWrite, pageTitle }: EventBannerCardProps) {
  //#region Hooks
  const upload = useUploadEventBanner()
  const remove = useRemoveEventBanner()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const send = () => {
    const file = files[0]
    if (!file) return
    upload.mutate({ eventId, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeBanner = () => {
    remove.mutate(eventId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionEventBanner" title="Banner">
      <Stack gap={4}>
        <Show when={hasBanner} fallback={<Text id="txtNoEventBanner" tone="muted">No Banner Yet.</Text>}>
          <EventBannerTile eventId={eventId} name={bannerName ?? 'Banner'} />
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileEventBanner"
            label={hasBanner ? 'Replace Banner' : 'Upload Banner'}
            value={files}
            onChange={setFiles}
            extensions={EVENT_FILE_LIMITS.image.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.image.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Row gap={2}>
            <Show when={files.length > 0}>
              <Button id="btnUploadEventBanner" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={send}>Upload Banner</Button>
            </Show>
            <Show when={hasBanner}>
              <Button id="btnRemoveEventBanner" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove Banner</Button>
            </Show>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveEventBanner"
        open={confirmRemove}
        title="Remove Banner"
        message="The Banner Will Be Deleted. This Cannot Be Undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeBanner}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
