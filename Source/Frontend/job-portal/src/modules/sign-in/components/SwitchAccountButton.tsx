import { Repeat } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Show } from '@app/components/layout'
import { Icon, IconButton } from '@app/components/ui'
import { useAccounts } from '../hooks/useSignIn'
import { SIGN_IN_PATHS } from '../utils/signInUtils'

/** The Switch Account button of the top bar: shown only to a person with more than one account; it opens Choose Your Account. The router passes it to the layout. */
export function SwitchAccountButton() {
  //#region Hooks
  const navigate = useNavigate()
  const { data: accounts } = useAccounts()
  //#endregion

  //#region Render
  return (
    <Show when={(accounts?.length ?? 0) > 1}>
      <IconButton id="ibtnSwitchAccount" label="Switch Account" icon={<Icon as={Repeat} size="md" />} onClick={() => { void navigate(SIGN_IN_PATHS.chooseAccount) }} />
    </Show>
  )
  //#endregion
}
