import { Download } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, ImagePreview, Modal, PageSpinner } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useLibraryFilePreview } from '../hooks/useFileLibrary'
import { isPreviewableImage } from '../validators/FileLibrary.validator'

export interface FilePreviewModalProps {
  /** The file to show (its title and stored name); `null` keeps the dialog closed. */
  file: { title: string; fileName: string } | null
  /** The title of the page, used for the error alert. */
  pageTitle: string
  onClose: () => void
}

/**
 * The preview of a library file (legacy eye button of the edit page; here also on the list): the stored file is fetched through the
 * forwarder (legacy `FileLibrary/PreviewFile`, which needs the bearer token, so a plain link cannot open it). An image is shown in the
 * dialog; any other type is offered as a download, because the app has no shared document viewer (PDF, Word, Excel).
 */
export function FilePreviewModal({ file, pageTitle, onClose }: FilePreviewModalProps) {
  //#region Hooks
  const preview = useLibraryFilePreview(file?.fileName)
  const url = useObjectUrl(preview.data)
  //#endregion

  //#region Functions
  const fileName = file?.fileName ?? ''
  const isImage = isPreviewableImage(fileName)
  //#endregion

  //#region Handlers
  const handleDownload = () => {
    if (preview.data) downloadBlob(preview.data, fileName)
  }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgFilePreview"
      open={file !== null}
      onClose={onClose}
      title={file?.title ?? 'File Preview'}
      size="xl"
      footer={<Button id="btnDownloadPreviewFile" startIcon={<Icon as={Download} />} disabled={!preview.data} onClick={handleDownload}>Download</Button>}
    >
      {preview.isLoading ? <PageSpinner /> : null}
      {preview.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(preview.error)}</Alert> : null}
      {preview.data ? (
        isImage
          ? <ImagePreview id="imgFilePreview" src={url} alt={file?.title ?? fileName} caption={fileName} aspect="banner" fit="contain" />
          : (
              <Stack gap={2}>
                <Text id="txtPreviewFileName" weight="semibold">{fileName}</Text>
                <Text id="txtPreviewNotAvailable" tone="muted">This file type cannot be shown here. Download it to open it.</Text>
              </Stack>
            )
      ) : null}
    </Modal>
  )
  //#endregion
}
