import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, IconButton, PrimaryCard } from '@app/components/ui'
import { useRemoveNewsFile, useUploadNewsFile } from '../hooks/useNews'
import type { NewsFile } from '../types/News.types'
import { NEWS_FILE_KIND, NEWS_FILE_LIMITS, validateNewsFiles } from '../validators/News.validator'
import { NewsGalleryTile } from './NewsImageTile'

export interface NewsGalleryCardProps {
  newsId: number
  /** The stored gallery images (kind 1), in their order. */
  images: NewsFile[]
  canWrite: boolean
  pageTitle: string
}

/** The gallery of a news item: JPEG or PNG images of at most 5 MB, at most 20, sent one by one; a writer removes one after a confirmation. Read only on the view page. */
export function NewsGalleryCard({ newsId, images, canWrite, pageTitle }: NewsGalleryCardProps) {
  //#region Hooks
  const upload = useUploadNewsFile()
  const remove = useRemoveNewsFile()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<NewsFile | null>(null)
  //#endregion

  //#region Functions
  const room = NEWS_FILE_LIMITS.image.maxCount - images.length
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsFiles(images, next, NEWS_FILE_KIND.image)
    if (check.message) notify.warning(pageTitle, check.message)
    setFiles(check.accepted)
  }

  const uploadAll = async () => {
    // One summary toast per batch: the API message of the last upload, or the failure that stopped the batch.
    let last: Awaited<ReturnType<typeof upload.mutateAsync>> | undefined
    for (const file of files) {
      try {
        last = await upload.mutateAsync({ newsId, kind: NEWS_FILE_KIND.image, file })
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
    if (last) notify.result(pageTitle, last)
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate({ newsId, fileId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="sectionNewsGallery" title="Gallery Images" description={canWrite ? `Up to ${String(NEWS_FILE_LIMITS.image.maxCount)} images; ${String(Math.max(room, 0))} more can be added.` : undefined}>
      <Stack gap={4}>
        <Show when={images.length === 0}>
          <Text id="txtNoNewsGalleryImages" tone="muted">No Gallery Images Yet.</Text>
        </Show>
        <Show when={images.length > 0}>
          <Grid cols={3}>
            {images.map((image) => (
              <NewsGalleryTile
                key={image.id}
                newsId={newsId}
                fileId={image.id}
                name={image.originalName}
                actions={canWrite ? <IconButton id={`btnDeleteNewsImage${String(image.id)}`} label={`Delete ${image.originalName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(image) }} /> : undefined}
              />
            ))}
          </Grid>
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileNewsGalleryImages"
            label="Add Gallery Images"
            multiple
            value={files}
            onChange={choose}
            extensions={NEWS_FILE_LIMITS.image.extensions}
            maxSizeMb={NEWS_FILE_LIMITS.image.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
          <Show when={files.length > 0}>
            <Button id="btnUploadNewsGalleryImages" startIcon={<Icon as={UploadCloud} />} loading={upload.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} Image${files.length === 1 ? '' : 's'}`}</Button>
          </Show>
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteNewsImage"
        open={toDelete !== null}
        title="Delete Gallery Image"
        message={toDelete ? `${toDelete.originalName} Will Be Deleted. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}
