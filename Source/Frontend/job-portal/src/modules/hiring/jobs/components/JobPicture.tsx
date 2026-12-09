import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useJobCover, useJobEmployerLogo } from '../hooks/useJobs'

export interface JobPictureProps {
  jobId: number
  title: string
  hasCover: boolean
  hasEmployerLogo: boolean
}

/**
 * The picture of a job, read from the API with the token: the cover photo as a wide banner, else the logo of the posting unit, else nothing. Used by Job
 * Details and the Preview step of the job form.
 */
export function JobPicture({ jobId, title, hasCover, hasEmployerLogo }: JobPictureProps) {
  //#region Hooks
  const cover = useJobCover(jobId, hasCover)
  const logo = useJobEmployerLogo(!hasCover && hasEmployerLogo)
  const coverUrl = useObjectUrl(hasCover ? cover.data : undefined)
  const logoUrl = useObjectUrl(!hasCover && hasEmployerLogo ? logo.data : undefined)
  //#endregion

  //#region Render
  if (hasCover) return <ImagePreview id={`imgJobCover${String(jobId)}`} src={coverUrl} alt={title} caption="Cover Photo" loading={cover.isLoading} aspect="banner" />
  if (hasEmployerLogo) return <ImagePreview id={`imgJobEmployerLogo${String(jobId)}`} src={logoUrl} alt={title} caption="Employer Logo" loading={logo.isLoading} aspect="square" fit="contain" />
  return null
  //#endregion
}
