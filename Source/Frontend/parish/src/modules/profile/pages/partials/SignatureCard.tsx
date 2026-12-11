import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, ImagePreview, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useProfileSignature, useRemoveSignature, useUploadSignature } from '../../hooks/useProfile'
import { PROFILE_SIGNATURE_LIMITS } from '../../validators/Profile.validator'

interface SignatureCardProps {
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The signature card of My Profile (owner request 2026-12-02): the stored signature, the choice of a PNG or JPEG file (at most 1 MB) with Upload, and Remove
 * after a confirmation. The signature is printed on the certificates the user signs. A user without a signature sees an empty frame, not an error.
 */
export function SignatureCard({ pageTitle }: SignatureCardProps) {
  //#region Hooks
  const signature = useProfileSignature()
  const signatureUrl = useObjectUrl(signature.data)
  const upload = useUploadSignature()
  const remove = useRemoveSignature()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const uploadSignature = () => {
    const file = files[0]
    if (!file) return
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeSignature = () => {
    remove.mutate(undefined, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="sectionSignature" title="Signature" description="Printed on the certificates you sign.">
      <Stack gap={4}>
        <Show when={signature.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(signature.error)}</Alert>
        </Show>
        <Row gap={4} align="start" wrap>
          <ImagePreview id="imgSignature" src={signatureUrl} alt="Signature" loading={signature.isLoading} aspect="thumb" fit="contain" />
          <Stack gap={3}>
            <FileDropzone id="fileSignature" label="Upload Signature" value={files} onChange={setFiles} extensions={PROFILE_SIGNATURE_LIMITS.extensions} maxSizeMb={PROFILE_SIGNATURE_LIMITS.maxSizeMb} onReject={(message) => { notify.warning(pageTitle, message) }} />
            <Row gap={2} wrap>
              <Show when={files.length > 0}>
                <Button id="btnUploadSignature" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={uploadSignature}>Upload Signature</Button>
              </Show>
              <Show when={Boolean(signature.data)}>
                <Button id="btnRemoveSignature" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setConfirmRemove(true) }}>Remove Signature</Button>
              </Show>
            </Row>
          </Stack>
        </Row>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveSignature"
        open={confirmRemove}
        title="Remove Signature"
        message="Are you sure to remove your Signature? This cannot be undone."
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeSignature}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </SecondaryCard>
  )
  //#endregion
}
