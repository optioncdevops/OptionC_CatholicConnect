import { useState } from 'react'
import { Trash2, UploadCloud, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, ImagePreview, Modal } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCertificateTemplateBanner, useRemoveCertificateBanner, useUploadCertificateBanner } from '../../hooks/useReportSettings'
import type { CertificateTemplate } from '../../types/ReportSetting.types'
import { CERTIFICATE_BANNER_FILE_LIMITS } from '../../validators/ReportSetting.validator'

/** The props of the banner dialog: the parish template, the page title for the toast, and what closes the dialog. */
export interface CertificateTemplateBannerModalProps {
  template: CertificateTemplate
  pageTitle: string
  onClose: () => void
}

/**
 * The banner of one parish template (Read/Write only): the picture its tile shows on Report Settings. The current banner (or the placeholder) is shown; a
 * PNG or JPEG of at most 1 MB is chosen and uploaded (it replaces the current one), or the current banner is removed after a confirmation. The API checks
 * the file again and answers the message the toast shows (F-11).
 */
export function CertificateTemplateBannerModal({ template, pageTitle, onClose }: CertificateTemplateBannerModalProps) {
  //#region Hooks
  const current = useCertificateTemplateBanner(template)
  const currentUrl = useObjectUrl(current.data)
  const upload = useUploadCertificateBanner()
  const remove = useRemoveCertificateBanner()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  const chosenUrl = useObjectUrl(files[0])
  //#endregion

  //#region Handlers
  const uploadBanner = () => {
    const file = files[0]
    if (!file) return
    upload.mutate({ id: template.id, banner: file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeBanner = () => {
    remove.mutate(template.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false); onClose() },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgTemplateBanner"
      open
      onClose={onClose}
      title="Template Banner"
      description={template.name}
      footer={
        <Row gap={2} justify="center" wrap>
          <Button id="btnUploadBanner" variant="primary" startIcon={<Icon as={UploadCloud} />} disabled={files.length === 0} loading={upload.isPending} onClick={uploadBanner}>Upload</Button>
          <Show when={template.hasBanner}>
            <Button id="btnRemoveBanner" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove Banner</Button>
          </Show>
          <Button id="btnCancelBanner" variant="outline" startIcon={<Icon as={X} />} disabled={upload.isPending} onClick={onClose}>Cancel</Button>
        </Row>
      }
    >
      <Stack gap={4}>
        <ImagePreview id="imgTemplateBanner" src={chosenUrl ?? currentUrl} alt={template.name} caption={files[0]?.name ?? (template.hasBanner ? 'Current Banner' : 'No Banner Yet')} fit="contain" loading={current.isLoading} />
        <FileDropzone
          id="fileTemplateBanner"
          label="Banner Image"
          hint="A PNG or JPEG image of at most 1 MB, shown on the template's tile."
          value={files}
          onChange={setFiles}
          extensions={CERTIFICATE_BANNER_FILE_LIMITS.extensions}
          maxSizeMb={CERTIFICATE_BANNER_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
      </Stack>
      <ConfirmDialog
        id="dlgRemoveBanner"
        open={confirmRemove}
        title="Remove Banner"
        message="Are you sure to remove the Banner of this Template? Its tile shows the placeholder again."
        confirmLabel="Remove"
        tone="danger"
        loading={remove.isPending}
        onConfirm={removeBanner}
        onCancel={() => { setConfirmRemove(false) }}
      />
    </Modal>
  )
  //#endregion
}
