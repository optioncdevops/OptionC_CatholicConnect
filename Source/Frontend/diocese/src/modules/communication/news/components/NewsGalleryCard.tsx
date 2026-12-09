import { useState, type ReactNode } from 'react'
import { Trash2 } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormSection } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { ConfirmDialog, Icon, IconButton, PrimaryCard } from '@app/components/ui'
import { useRemoveNewsFile } from '../hooks/useNews'
import type { NewsFile } from '../types/News.types'
import { NEWS_FILE_KIND, NEWS_FILE_LIMITS, validateNewsFiles } from '../validators/News.validator'
import { NewsGalleryTile } from './NewsImageTile'

export interface NewsGalleryCardProps {
  /** The saved item, or `undefined` on the add page (nothing stored yet). */
  newsId: number | undefined
  /** The stored gallery images (kind 1), in their order. */
  images: NewsFile[]
  canWrite: boolean
  pageTitle: string
  /** `primary` on the view page (a card of its own), `secondary` inside the form's Files section. */
  level?: 'primary' | 'secondary'
  /** The images picked and not sent yet (the form sends them after its save); left out, no dropzone is shown. */
  queued?: File[]
  onQueue?: (files: File[]) => void
  /** The form is being saved: the delete buttons wait. */
  busy?: boolean
}

/**
 * The gallery of a news item: JPEG or PNG images of at most 5 MB, at most 20. On the form a writer queues new ones (sent by Save) and deletes a stored one at
 * once after a confirmation. Read only on the view page.
 */
export function NewsGalleryCard({ newsId, images, canWrite, pageTitle, level = 'primary', queued, onQueue, busy = false }: NewsGalleryCardProps) {
  //#region Hooks
  const remove = useRemoveNewsFile()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [toDelete, setToDelete] = useState<NewsFile | null>(null)
  //#endregion

  //#region Functions
  const room = NEWS_FILE_LIMITS.image.maxCount - images.length
  const description = canWrite ? `Up to ${String(NEWS_FILE_LIMITS.image.maxCount)} images; ${String(Math.max(room, 0))} more can be added.` : undefined
  //#endregion

  //#region Handlers
  const choose = (next: File[]) => {
    const check = validateNewsFiles(images, next, NEWS_FILE_KIND.image)
    setError(check.message)
    onQueue?.(check.accepted)
  }

  const confirmDelete = () => {
    if (!toDelete || newsId === undefined) return
    remove.mutate({ newsId, fileId: toDelete.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  const body: ReactNode = (
    <>
      <Stack gap={4}>
        <Show when={images.length === 0}>
          <Text id="txtNoNewsGalleryImages" tone="muted">No Gallery Images Yet.</Text>
        </Show>
        <Show when={newsId !== undefined && images.length !== 0}>
          <Grid cols={3}>
            {images.map((image) => (
              <NewsGalleryTile
                key={image.id}
                newsId={newsId ?? 0}
                fileId={image.id}
                name={image.originalName}
                actions={canWrite ? <IconButton id={`btnDeleteNewsImage${String(image.id)}`} label={`Delete ${image.originalName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} disabled={busy} onClick={() => { setToDelete(image) }} /> : undefined}
              />
            ))}
          </Grid>
        </Show>
        <Show when={canWrite && onQueue !== undefined && room > 0}>
          <FileDropzone
            id="fileNewsGalleryImages"
            label="Add Gallery Images"
            multiple
            value={queued ?? []}
            onChange={choose}
            error={error}
            extensions={NEWS_FILE_LIMITS.image.extensions}
            maxSizeMb={NEWS_FILE_LIMITS.image.maxSizeMb}
          />
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteNewsImage"
        open={toDelete !== null}
        title="Delete Gallery Image"
        message="Are you sure to delete this Gallery Image? This cannot be undone."
        recordName={toDelete?.originalName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </>
  )
  return level === 'secondary'
    ? <FormSection id="sectionNewsGallery" title="Gallery Images" description={description} level="secondary">{body}</FormSection>
    : <PrimaryCard id="sectionNewsGallery" title="Gallery Images" description={description}>{body}</PrimaryCard>
  //#endregion
}
