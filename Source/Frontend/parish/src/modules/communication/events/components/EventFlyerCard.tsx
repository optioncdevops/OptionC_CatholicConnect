import { useState, type ReactNode } from 'react'
import { FileDown, Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { saveFile } from '@app/utilities/fileDownload'
import { formatFileSize } from '@app/utilities/fileSize'
import { useEventFileDownload, useRemoveEventFile } from '../hooks/useEvents'
import type { EventFile } from '../types/Event.types'
import { isImageFile } from '../utils/eventUtils'
import { EVENT_FILE_KIND, EVENT_FILE_LIMITS, validateEventFiles } from '../validators/Event.validator'
import { EventGalleryTile } from './EventImageTile'

export interface EventFlyerCardProps {
  /** The saved event, or `undefined` on the add page (nothing is stored yet). */
  eventId: number | undefined
  /** The stored flyer (kind 2), when there is one. */
  flyer: EventFile | undefined
  canWrite: boolean
  pageTitle: string
  /** The flyer chosen and not sent yet (the form): the form page sends it after the event is saved. Left out on the view page. */
  queued?: File[]
  onQueue?: (files: File[]) => void
  /** The form is being saved: Remove Flyer waits. */
  disabled?: boolean
  /** `secondary` inside the Files section of the form; `primary` (default) on the view page. */
  level?: 'primary' | 'secondary'
}

/**
 * The flyer of an event: one JPEG, PNG or PDF file of at most 10 MB. An image is shown, a PDF is downloaded through the API with the token (never a bare URL).
 * In the form a writer queues a new flyer (Save sends it; it replaces the stored one) and removes the stored one at once after a confirmation. Read only on the view page.
 */
export function EventFlyerCard({ eventId, flyer, canWrite, pageTitle, queued = [], onQueue, disabled, level = 'primary' }: EventFlyerCardProps) {
  //#region Hooks
  const { mutate: openFile, isPending: isDownloading } = useEventFileDownload()
  const remove = useRemoveEventFile()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Functions
  const canQueue = canWrite && onQueue !== undefined
  const stored = eventId !== undefined ? flyer : undefined
  const description = canQueue ? 'One JPEG, PNG or PDF file; a new flyer replaces the current one.' : undefined
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateEventFiles(stored ? [stored] : [], next, EVENT_FILE_KIND.flyer)
    setError(check.message)
    onQueue?.(check.accepted.slice(0, 1))
  }

  const download = () => {
    if (!stored || eventId === undefined) return
    openFile({ eventId, fileId: stored.id }, {
      onSuccess: (file) => { saveFile(file, stored.originalName) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeFlyer = () => {
    if (!stored || eventId === undefined) return
    remove.mutate({ eventId, fileId: stored.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  const content: ReactNode = (
    <>
      <Stack gap={4}>
        <Show when={stored} fallback={<Text id="txtNoEventFlyer" tone="muted">No Flyer Yet.</Text>}>
          {stored && isImageFile(stored)
            ? <EventGalleryTile eventId={eventId ?? 0} fileId={stored.id} name={stored.originalName} aspect="photo" />
            : (
                <Row gap={3} wrap>
                  <Text id="txtEventFlyerName" as="span">{stored ? `${stored.originalName} (${formatFileSize(stored.sizeBytes)})` : ''}</Text>
                  <Button id="btnDownloadEventFlyer" variant="outline" startIcon={<Icon as={FileDown} />} loading={isDownloading} onClick={download}>Download Flyer</Button>
                </Row>
              )}
        </Show>
        <Show when={canQueue}>
          <FileDropzone
            id="fileEventFlyer"
            label={stored ? 'Replace Flyer' : 'Upload Flyer'}
            value={queued}
            onChange={choose}
            error={error}
            extensions={EVENT_FILE_LIMITS.flyer.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.flyer.maxSizeMb}
          />
        </Show>
        <Show when={canWrite && stored}>
          <Row gap={2}>
            <Button id="btnRemoveEventFlyer" variant="outline" startIcon={<Icon as={Trash2} />} disabled={disabled} onClick={() => { setConfirmRemove(true) }}>Remove Flyer</Button>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveEventFlyer"
        open={confirmRemove}
        title="Remove Flyer"
        message="Are you sure to delete this Flyer? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeFlyer}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </>
  )
  return level === 'secondary'
    ? <FormSection id="sectionEventFlyer" title="Flyer" description={description} level="secondary">{content}</FormSection>
    : <PrimaryCard id="sectionEventFlyer" title="Flyer" description={description}>{content}</PrimaryCard>
  //#endregion
}
