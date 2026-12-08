import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useJobCover } from '../../hooks/useJobSearch'

export interface JobCoverProps {
  jobId: number
  title: string
  hasCover: boolean
}

/** The cover photo of a job as a wide banner, read from the API with the token (nothing when the job has none). */
export function JobCover({ jobId, title, hasCover }: JobCoverProps) {
  //#region Hooks
  const cover = useJobCover(jobId, hasCover)
  const url = useObjectUrl(hasCover ? cover.data : undefined)
  //#endregion

  //#region Render
  if (!hasCover) return null
  return <ImagePreview id={`imgJobCover${String(jobId)}`} src={url} alt={title} caption="Cover Photo" loading={cover.isLoading} aspect="banner" />
  //#endregion
}
