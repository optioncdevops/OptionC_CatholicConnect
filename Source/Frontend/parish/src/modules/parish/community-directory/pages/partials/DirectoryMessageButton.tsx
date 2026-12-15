import { useNavigate } from 'react-router-dom'
import { MessageSquareText } from '@app/components/icons/fontAwesome'
import { Icon, IconButton } from '@app/components/ui'
import { COMMUNICATION_CENTER_PATH, messageRouteState } from '../../utils/communityDirectoryUtils'

/**
 * The Message icon button of a person of the directory (a tooltip and the accessible name "Message {name}"): opens the Communication Center on New Message addressed to that person. Draws nothing when the API sent
 * no `userId` (the person has no active sign-in account, or is the signed-in user), unless `toOffice` is set: then New Message is addressed to the parish office under
 * that name (an association whose head does not sign in). `subject` fills the subject. The API checks the recipient again when the message is sent.
 */
export default function DirectoryMessageButton({ id, userId, name, toOffice, subject }: { id: string; userId: number | null; name: string; toOffice?: boolean; subject?: string }) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  if (userId === null && !toOffice) return null
  return (
    <IconButton id={id} label={`Message ${name}`} tip="Message" tone="primary" size="sm" icon={<Icon as={MessageSquareText} />} onClick={() => { void navigate(COMMUNICATION_CENTER_PATH, { state: messageRouteState(userId, name, subject) }) }} />
  )
  //#endregion
}
