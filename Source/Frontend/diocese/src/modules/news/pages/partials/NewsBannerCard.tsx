import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, PrimaryCard } from '@app/components/ui'
import { NewsBannerTile } from '../../components/NewsImageTile'
import { useRemoveNewsBanner, useUploadNewsBanner } from '../../hooks/useNews'
import { NEWS_FILE_LIMITS } from '../../validators/News.validator'

export interface NewsBannerCardProps {
  newsId: number
  hasBanner: boolean
  bannerName: string | null
  canWrite: boolean
  pageTitle: string
}

/** The banner of a saved news item: the current image, Upload Banner (JPEG or PNG of at most 5 MB, replacing the current one) and Remove Banner after a confirmation. */
export function NewsBannerCard({ newsId, hasBanner, bannerName, canWrite, pageTitle }: NewsBannerCardProps) {
  //#region Hooks
  const upload = useUploadNewsBanner()
  const remove = useRemoveNewsBanner()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [confirmRemove, setConfirmRemove] = useState(false)
  //#endregion

  //#region Handlers
  const send = () => {
    const file = files[0]
    if (!file) return
    upload.mutate({ newsId, file }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFiles([]) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const removeBanner = () => {
    remove.mutate(newsId, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirmRemove(false) },
      onError: (e) => { notify.failure(pageTitle, e); setConfirmRemove(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionNewsBanner" title="Banner">
      <Stack gap={4}>
        <Show when={hasBanner} fallback={<Text id="txtNoNewsBanner" tone="muted">No Banner Yet.</Text>}>
          <NewsBannerTile newsId={newsId} name={bannerName ?? 'Banner'} />
        </Show>
        <Show when={canWrite}>
          <FileDropzone
            id="fileNewsBanner"
            label={hasBanner ? 'Replace Banner' : 'Upload Banner'}
            value={files}
            onChange={setFiles}
            extensions={NEWS_FILE_LIMITS.image.extensions}
            maxSizeMb={NEWS_FILE_LIMITS.image.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Row gap={2}>
            <Show when={files.length > 0}>
              <Button id="btnUploadNewsBanner" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={send}>Upload Banner</Button>
            </Show>
            <Show when={hasBanner}>
              <Button id="btnRemoveNewsBanner" variant="outline" startIcon={<Icon as={Trash2} />} disabled={upload.isPending} onClick={() => { setConfirmRemove(true) }}>Remove Banner</Button>
            </Show>
          </Row>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgRemoveNewsBanner"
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
