import { useState } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useEmployerLogo, useRemoveEmployerLogo } from '../../hooks/useEmployerProfile'
import { EMPLOYER_FILE_LIMITS, EMPLOYER_LOGO_HINT, validateEmployerLogo } from '../../validators/EmployerProfile.validator'

export interface EmployerLogoCardProps {
  hasLogo: boolean
  unitName: string
  pageTitle: string
  /** The logo picked and not sent yet: the form sends it after its save. */
  queued: File[]
  onQueue: (files: File[]) => void
  /** The form is being saved: Remove Logo waits. */
  busy: boolean
}

/**
 * The Logo section of the Employer Profile: the stored logo (read through the API with the token), a dropzone that queues a JPEG, PNG or WebP (size in `EMPLOYER_FILE_LIMITS`)
 * (sent by Save, replacing the stored one; the picked file is shown at once) and Remove Logo, which deletes the stored logo after a confirmation.
 */
export function EmployerLogoCard({ hasLogo, unitName, pageTitle, queued, onQueue, busy }: EmployerLogoCardProps) {
  //#region Hooks
  const logo = useEmployerLogo(hasLogo)
  const remove = useRemoveEmployerLogo()
  const storedUrl = useObjectUrl(hasLogo ? logo.data : undefined)
  const queuedUrl = useObjectUrl(queued[0])
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const [file] = next
    const problem = file ? validateEmployerLogo(file) : undefined
    setError(problem)
    onQueue(file && !problem ? [file] : [])
  }

  const removeLogo = () => {
    remove.mutate(undefined, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionEmployerLogo" title="Logo" description={EMPLOYER_LOGO_HINT}>
      <Stack gap={4}>
        <Show when={hasLogo || queued.length > 0} fallback={<Text id="txtNoEmployerLogo" tone="muted">No logo yet.</Text>}>
          <ImagePreview id="imgEmployerLogo" src={queuedUrl ?? storedUrl} alt={unitName} caption={queued.length > 0 ? 'New Logo (Saved With Save)' : 'Current Logo'} loading={hasLogo && queued.length === 0 && logo.isLoading} aspect="square" fit="contain" />
        </Show>
        <FileDropzone
          id="fileEmployerLogo"
          label={hasLogo ? 'Replace Logo' : 'Upload Logo'}
          value={queued}
          onChange={choose}
          error={error}
          extensions={EMPLOYER_FILE_LIMITS.extensions}
          maxSizeMb={EMPLOYER_FILE_LIMITS.maxSizeMb}
        />
        <Show when={hasLogo}>
          <Row gap={2}>
            <Button id="btnRemoveEmployerLogo" variant="outline" startIcon={<Icon as={Trash2} />} disabled={busy} onClick={() => { setConfirmRemove(true) }}>Remove Logo</Button>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveEmployerLogo"
        open={confirmRemove}
        title="Remove Logo"
        message="Are you sure to delete this logo? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeLogo}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </FormSection>
  )
  //#endregion
}
