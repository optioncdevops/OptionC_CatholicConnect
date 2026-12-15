import { Avatar } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useFamilyMemberPhoto } from '../../hooks/useFamilyProfile'

export interface FamilyMemberAvatarProps {
  memberId: number
  name: string
  hasPhoto: boolean
  size?: 'sm' | 'md' | 'lg'
}

/** The photo of a member of the family, or the initials when the member has none (a photo is never required). */
export function FamilyMemberAvatar({ memberId, name, hasPhoto, size = 'sm' }: FamilyMemberAvatarProps) {
  //#region Hooks
  const photo = useFamilyMemberPhoto(memberId, hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  //#endregion

  //#region Render
  return <Avatar name={name} src={photoUrl} size={size} />
  //#endregion
}
