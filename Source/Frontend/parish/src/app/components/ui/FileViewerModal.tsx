import { FileDown } from '@app/components/icons/fontAwesome'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { Alert } from './Alert'
import { Button } from './Button'
import { Icon } from './Icon'
import { Modal } from './Modal'
import { Skeleton } from './Skeleton'

export interface FileViewerModalProps {
  id?: string
  open: boolean
  title: string
  /** The file the API sent; none while it loads. */
  file: Blob | undefined
  loading?: boolean
  /** The message when the file could not be read. */
  error?: string
  onClose: () => void
  /** Saves the file; the Download button shows only with it. */
  onDownload?: () => void
}

/** Shows a file the API served (a PDF or a picture) in a dialog: the picture as an image, the PDF in the browser's own viewer; any other type offers the download. */
export function FileViewerModal({ id, open, title, file, loading, error, onClose, onDownload }: FileViewerModalProps) {
  const url = useObjectUrl(open ? file : undefined)
  const type = file?.type.toLowerCase() ?? ''
  const isImage = type.startsWith('image/')
  const isPdf = type === 'application/pdf'
  return (
    <Modal
      id={id}
      open={open}
      onClose={onClose}
      title={title}
      size="2xl"
      footer={(
        <>
          {onDownload && file ? <Button id={id ? `${id}Download` : undefined} variant="outline" startIcon={<Icon as={FileDown} />} onClick={onDownload}>Download</Button> : null}
          <Button id={id ? `${id}Done` : undefined} variant="outline" onClick={onClose}>Close</Button>
        </>
      )}
    >
      {loading ? <Skeleton height="lg" /> : null}
      {error ? <Alert tone="danger" title={title}>{error}</Alert> : null}
      {url && isImage ? <img src={url} alt={title} className="mx-auto max-h-[70vh] max-w-full object-contain" /> : null}
      {url && isPdf ? <iframe src={url} title={title} className="h-[70vh] w-full rounded-lg border border-line" /> : null}
      {file && !isImage && !isPdf ? <p className="text-sm text-fg-muted">This file cannot be shown here. Use Download to open it.</p> : null}
    </Modal>
  )
}
