import { useState } from 'react'
import { Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormActions } from '@app/components/formControls'
import { Grid, Show, Stack, Text } from '@app/components/layout'
import { Button, ConfirmDialog, Icon, IconButton, ImagePreview, SecondaryCard } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useBannerImage, useDeleteBanner, useUploadBanner } from '../../hooks/useGeneralSettings'
import type { BannerImage } from '../../types/GeneralSetting.types'
import { BANNER_FILE_LIMITS, validateBannerCount } from '../../validators/GeneralSetting.validator'

interface BannerTileProps {
  banner: BannerImage
  canWrite: boolean
  onDelete: (banner: BannerImage) => void
}

/** One stored banner: its image from the API (an object URL while the page lives) with the uploaded name and, for a writer, the delete button. */
function BannerTile({ banner, canWrite, onDelete }: BannerTileProps) {
  //#region Hooks
  const image = useBannerImage(banner.id)
  const url = useObjectUrl(image.data)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgBanner${String(banner.id)}`}
      src={url}
      alt={banner.originalFileName}
      loading={image.isLoading}
      aspect="banner"
      actions={canWrite ? <IconButton id={`btnDeleteBanner${String(banner.id)}`} label={`Delete ${banner.originalFileName}`} tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { onDelete(banner) }} /> : undefined}
    />
  )
  //#endregion
}

export interface BannerImagesCardProps {
  banners: BannerImage[]
  canWrite: boolean
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
}

/**
 * The Banner Images card of General Settings: the stored banners of the diocese (at most 10) and, for a writer, the upload of new ones (PNG or JPEG,
 * at most 2 MB each, sent one by one) and the delete of a stored one after a confirmation. Files beyond the free places are refused when they are chosen (and again
 * before an upload starts); the API refuses the eleventh banner too.
 */
export function BannerImagesCard({ banners, canWrite, pageTitle }: BannerImagesCardProps) {
  //#region Hooks
  const upload = useUploadBanner()
  const remove = useDeleteBanner()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [toDelete, setToDelete] = useState<BannerImage | null>(null)
  //#endregion

  //#region Functions
  const room = BANNER_FILE_LIMITS.maxCount - banners.length
  //#endregion

  //#region Handlers
  // More files than free places are refused with the validator's message; the ones that fit are kept.
  const chooseFiles = (chosen: File[]) => {
    const problem = validateBannerCount(chosen.length, banners.length)
    if (problem) notify.warning(pageTitle, problem)
    setFiles(problem ? chosen.slice(0, Math.max(room, 0)) : chosen)
  }

  const uploadAll = async () => {
    const problem = validateBannerCount(files.length, banners.length)
    if (problem) {
      notify.warning(pageTitle, problem)
      return
    }
    for (const file of files) {
      try {
        notify.result(pageTitle, await upload.mutateAsync(file))
        setFiles((current) => current.filter((item) => item !== file))
      } catch (e) {
        notify.failure(pageTitle, e)
        return
      }
    }
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      title="Banner Images"
      description={`Up to ${String(BANNER_FILE_LIMITS.maxCount)} images shown on the diocese pages (recommended ${String(BANNER_FILE_LIMITS.recommendedWidth)} × ${String(BANNER_FILE_LIMITS.recommendedHeight)} pixels, a wide 3:1 image); ${String(Math.max(room, 0))} more can be added.`}
      footer={canWrite && room > 0 && files.length > 0 ? (
        <FormActions variant="inline">
          <Button id="btnUploadBanners" startIcon={<Icon as={UploadCloud} />} size="md" loading={upload.isPending} onClick={() => { void uploadAll() }}>{`Upload ${String(files.length)} Image${files.length === 1 ? '' : 's'}`}</Button>
        </FormActions>
      ) : undefined}
    >
      <Stack gap={4}>
        <Show when={banners.length === 0}>
          <Text id="txtNoBanners" tone="muted">No Banner Images Yet.</Text>
        </Show>
        <Show when={banners.length > 0}>
          <Grid cols={3}>
            {banners.map((banner) => <BannerTile key={banner.id} banner={banner} canWrite={canWrite} onDelete={setToDelete} />)}
          </Grid>
        </Show>
        <Show when={canWrite && room > 0}>
          <FileDropzone
            id="fileBanner"
            label="Upload Banner Images"
            multiple
            value={files}
            onChange={chooseFiles}
            extensions={BANNER_FILE_LIMITS.extensions}
            maxSizeMb={BANNER_FILE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.warning(pageTitle, message) }}
          />
        </Show>
      </Stack>
      <ConfirmDialog
        id="dlgDeleteBanner"
        open={toDelete !== null}
        title="Delete Banner Image"
        message="Are you sure to delete this Banner Image? This cannot be undone."
        recordName={toDelete?.originalFileName}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </SecondaryCard>
  )
  //#endregion
}
