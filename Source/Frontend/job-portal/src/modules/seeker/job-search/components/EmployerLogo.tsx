import { ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useEmployerLogo } from '../hooks/useJobSearch'
import type { EmployerProfile } from '../types/JobSearch.types'

export interface EmployerLogoProps {
  /** The prefix of the id (`employerPage`, `jobEmployer`), so the logo can sit on two pages. */
  idPrefix: string
  employer: EmployerProfile
}

/** The logo of an employer, read from the API with the token (only when it has one; nothing otherwise). Used by the Employer page and the job page. */
export function EmployerLogo({ idPrefix, employer }: EmployerLogoProps) {
  //#region Hooks
  const logo = useEmployerLogo(employer, employer.hasLogo)
  const url = useObjectUrl(employer.hasLogo ? logo.data : undefined)
  //#endregion

  //#region Render
  if (!employer.hasLogo) return null
  return <ImagePreview id={`img${idPrefix}Logo`} src={url} alt={employer.name} loading={logo.isLoading} aspect="thumb" fit="contain" />
  //#endregion
}
