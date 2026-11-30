import type { ReactNode } from 'react'
import { Avatar, ImagePreview } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useSponsorLogo } from '../hooks/useSponsors'
import type { Sponsor } from '../types/Sponsor.types'

export interface SponsorLogoProps {
  eventId: number
  sponsor: Sponsor
}

/** The logo of a sponsor as a small round picture of a list row: its file from the API, or the initials of the name when the sponsor has none. */
export function SponsorAvatar({ eventId, sponsor }: SponsorLogoProps) {
  //#region Hooks
  const file = useSponsorLogo(eventId, sponsor.id, sponsor.logoFileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return <Avatar name={sponsor.name} src={url} size="sm" />
  //#endregion
}

export interface SponsorLogoTileProps extends SponsorLogoProps {
  /** The remove button of the form; none when the sponsor cannot be changed. */
  actions?: ReactNode
}

/** The stored logo of a sponsor in the form: its file from the API, or a placeholder when the sponsor has none. */
export function SponsorLogoTile({ eventId, sponsor, actions }: SponsorLogoTileProps) {
  //#region Hooks
  const file = useSponsorLogo(eventId, sponsor.id, sponsor.logoFileName)
  const url = useObjectUrl(file.data)
  //#endregion

  //#region Render
  return (
    <ImagePreview
      id={`imgSponsorLogo${String(sponsor.id)}`}
      src={url}
      alt={sponsor.name}
      caption={sponsor.logoFileName ? 'Sponsor Logo' : 'No Logo'}
      loading={Boolean(sponsor.logoFileName) && file.isLoading}
      aspect="square"
      actions={actions}
    />
  )
  //#endregion
}
