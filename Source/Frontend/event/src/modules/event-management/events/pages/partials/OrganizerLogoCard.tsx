import { useState } from 'react'
import { UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileUpload } from '@app/components/form'
import { Show, Stack, Text } from '@app/components/layout'
import { Button, PrimaryCard, Icon } from '@app/components/ui'
import { OrganizerLogoTile } from '../../components/EventImageTile'
import { useUploadOrganizerLogo } from '../../hooks/useEventFiles'
import { EVENT_FILE_LIMITS, validateEventLogo } from '../../validators/Event.validator'

export interface OrganizerLogoCardProps {
  eventId: number
  /** The stored logo file name of the event; none when the event has no logo. */
  fileName: string | null
  /** True for a Completed event: the logo is shown but cannot be replaced. */
  locked: boolean
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/** The Organizer Logo card of the event form: the stored logo (no empty placeholder box when there is none) and, unless the event is locked, the upload of a new one (PNG, JPEG or GIF, at most 1 MB; it replaces the stored one). */
export function OrganizerLogoCard({ eventId, fileName, locked, pageTitle }: OrganizerLogoCardProps) {
  //#region Hooks
  const upload = useUploadOrganizerLogo()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  //#endregion

  //#region Handlers
  const uploadLogo = () => {
    const file = files[0]
    if (!file) return
    const problem = validateEventLogo(file)
    if (problem) {
      notify.warning(pageTitle, problem)
      return
    }
    upload.mutate({ eventId, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard title="Organizer Logo">
      <Stack gap={4}>
        <Show when={fileName !== null && locked}>
          <OrganizerLogoTile eventId={eventId} fileName={fileName} />
        </Show>
        <Show when={fileName === null && locked}>
          <Text id="txtNoOrganizerLogo" tone="muted">No Organizer Logo Yet.</Text>
        </Show>
        <Show when={!locked}>
          <FileUpload
            id="fileOrganizerLogo"
            label="Upload Organizer Logo"
            value={files}
            onChange={setFiles}
            extensions={EVENT_FILE_LIMITS.extensions}
            maxSizeMb={EVENT_FILE_LIMITS.logoMaxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
            preview={fileName !== null ? <OrganizerLogoTile eventId={eventId} fileName={fileName} compact /> : undefined}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadOrganizerLogo" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={uploadLogo}>Upload Logo</Button>
          </Show>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
