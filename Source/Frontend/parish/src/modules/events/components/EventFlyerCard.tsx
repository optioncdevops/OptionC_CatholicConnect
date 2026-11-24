import { useState } from 'react'
import { FileDown, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useEventFileDownload, useRemoveEventFile, useUploadEventFile } from '../hooks/useEvents'
import type { EventFile } from '../types/Event.types'
import { isImageFile } from '../utils/eventUtils'
import { EVENT_FILE_KIND, EVENT_FILE_LIMITS, validateEventFiles } from '../validators/Event.validator'
import { EventGalleryTile } from './EventImageTile'

export interface EventFlyerCardProps {
  eventId: number
  /** The stored flyer (kind 2), when there is one. */
  flyer: EventFile | undefined
  canWrite: boolean
  pageTitle: string
}

/**
 * The flyer of an event: one JPEG, PNG or PDF file of at most 10 MB. An image is shown, a PDF is downloaded through the API with the token (never a bare URL).
 * A writer sends a new flyer (it replaces the stored one) and removes it after a confirmation. Read only on the view page.
 */
export function EventFlyerCard({ eventId, flyer, canWrite, pageTitle }: EventFlyerCardProps) {
  //#region Hooks
  const { mutate: openFile, isPending: isDownloading } = useEventFileDownload()
  const upload = useUploadEventFile()
  const remove = useRemoveEventFile()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateEventFiles(flyer ? [flyer] : [], next, EVENT_FILE_KIND.flyer)
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const send = () => {
    const file = files[0]
    if (!file) return
    upload.mutate({ eventId, kind: EVENT_FILE_KIND.flyer, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const download = () => {
    if (!flyer) return
    openFile({ eventId, fileId: flyer.id }, {
      onSuccess: (file) => { saveFile(file, flyer.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeFlyer = () => {
    if (!flyer) return
    remove.mutate({ eventId, fileId: flyer.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionEventFlyer" title="Flyer" description={canWrite ? 'One JPEG, PNG or PDF file; a new flyer replaces the current one.' : undefined}>
      <Stack gap={4}>
        <Show when={flyer} fallback={<Text id="txtNoEventFlyer" tone="muted">No Flyer Yet.</Text>}>
          {flyer && isImageFile(flyer)
            ? <EventGalleryTile eventId={eventId} fileId={flyer.id} name={flyer.originalName} aspect="photo" />
            : (
                <Row gap={3} wrap>
                  <Text id="txtEventFlyerName" as="span">{flyer ? `${flyer.originalName} (${formatFileSize(flyer.sizeBytes)})` : ''}</Text>
                  <Button id="btnDownloadEventFlyer" variant="outline" startIcon={<Icon as={FileDown} />} loading={isDownloading} onClick={download}>Download Flyer</Button>
                </Row>
              )}
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileEventFlyer"
            label={flyer ? 'Replace Flyer' : 'Upload Flyer'}
            value={files}
            onChange={choose}
            extensions={EVENT_FILE_LIMITS.flyer.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.flyer.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Row gap={2}>
            <Show when={files.length > 0}>
              <Button id="btnUploadEventFlyer" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={send}>Upload Flyer</Button>
            </Show>
            <Show when={flyer}>
              <Button id="btnRemoveEventFlyer" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove Flyer</Button>
            </Show>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveEventFlyer"
        open={confirmRemove}
        title="Remove Flyer"
        message="The Flyer Will Be Deleted. This Cannot Be Undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeFlyer}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
