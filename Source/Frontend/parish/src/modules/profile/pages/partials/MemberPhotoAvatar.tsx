import { Avatar } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useMemberPhoto } from '../../hooks/useProfile'

export interface MemberPhotoAvatarProps {
  memberId: number
  name: string
  hasPhoto: boolean
  size?: 'sm' | 'md' | 'lg'
}

/** The photo of the member or of a member of the family, or the initials when there is none (a photo is never required). */
export function MemberPhotoAvatar({ memberId, name, hasPhoto, size = 'sm' }: MemberPhotoAvatarProps) {
  //#region Hooks
  const photo = useMemberPhoto(memberId, hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  //#endregion

  //#region Render
  return <Avatar name={name} src={photoUrl} size={size} />
  //#endregion
}
